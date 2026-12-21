using Npgsql;
using System.Text.Json;

internal static class ExtendedLifecycleTests
{
    private sealed record Source(Guid Id, string Mode, Guid Owner, int Quantity, Guid? Order);
    internal static async Task Run(Func<Task<NpgsqlConnection>> open, string root)
    {
        var marker = "shared-lifecycle-runtime-" + Guid.NewGuid().ToString("N");
        var output = Path.Combine(root, "tmp/shared-platform-20261220");
        Directory.CreateDirectory(output);
        // Persist cleanup scope before any fixture can be committed. No credentials are included.
        await File.WriteAllTextAsync(Path.Combine(output, "lifecycle-extended-cleanup.json"),
            JsonSerializer.Serialize(new { marker, table = "app.acquisition_transition", scope = "source_snapshot.testRun", requiresAdministrativeFixtureCleanup = true }));
        var checks = new List<string>();
        var sources = new List<Source>();
        await using (var c = await open())
        await using (var q = new NpgsqlCommand("""
            SELECT * FROM (
              (SELECT i.id,'trove'::text AS mode,o.buyer_user_id AS owner,i.quantity,o.id AS order_id
               FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
               WHERE o.status='completed' AND o.completed_at IS NOT NULL AND i.listing_id IS NOT NULL AND o.inventory_restored_at IS NULL
                AND EXISTS(SELECT 1 FROM app.shipment s WHERE s.order_id=o.id AND s.status='delivered')
                AND (o.payment_method='cod' AND o.payment_state='offline_recorded' OR o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed')
                AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.order_item_id=i.id)
                AND NOT EXISTS(SELECT 1 FROM app.trove_refund_resolution r WHERE r.order_id=o.id)
               ORDER BY i.id LIMIT 1)
              UNION ALL
              (SELECT t.id,'reuse',t.buyer_user_id,t.quantity,NULL::uuid FROM app.reuse_transaction t
               WHERE t.status='completed' AND t.completed_at IS NOT NULL AND t.payment_state IN ('offline_recorded','sandbox_confirmed')
                AND t.inventory_restored_at IS NULL AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.reuse_transaction_id=t.id)
                AND NOT EXISTS(SELECT 1 FROM app.reuse_refund_resolution r WHERE r.transaction_id=t.id)
               ORDER BY t.id LIMIT 1)
            ) sources
            """, c))
        await using (var r = await q.ExecuteReaderAsync())
            while (await r.ReadAsync()) sources.Add(new(r.GetGuid(0), r.GetString(1), r.GetGuid(2), r.GetInt32(3), r.IsDBNull(4) ? null : r.GetGuid(4)));
        if (sources.Count != 2) throw new Exception("Both existing eligible source modes are required.");

        async Task<NpgsqlCommand> Command(NpgsqlConnection c, NpgsqlTransaction tx, Source source, string sql, Guid? request = null)
        {
            await using var actor = new NpgsqlCommand("SELECT set_config('app.lifecycle_actor',@actor,true)", c, tx);
            actor.Parameters.AddWithValue("actor", source.Owner.ToString());
            await actor.ExecuteNonQueryAsync();
            var command = new NpgsqlCommand(sql, c, tx) { CommandTimeout = 20 };
            command.Parameters.AddWithValue("owner", source.Owner);
            command.Parameters.AddWithValue("mode", source.Mode);
            command.Parameters.AddWithValue("source", source.Id);
            command.Parameters.AddWithValue("qty", source.Quantity);
            command.Parameters.AddWithValue("request", request ?? Guid.NewGuid());
            command.Parameters.AddWithValue("snapshot", JsonSerializer.Serialize(new { testRun = marker }));
            command.Parameters.AddWithValue("order", source.Order ?? source.Id);
            return command;
        }
        const string insert = """
            INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
            VALUES(@owner,@mode,@source,'haven',@qty,@request,@snapshot::jsonb) RETURNING id
            """;
        static string Refund(Source s) => s.Mode == "trove"
            ? "INSERT INTO app.trove_refund_resolution(order_id,amount_minor,method,state) VALUES(@order,1,'cod','pending_offline')"
            : "INSERT INTO app.reuse_refund_resolution(transaction_id,amount_minor,method,state) VALUES(@source,1,'cod','pending_offline')";
        static string Return(Source s) => s.Mode == "trove"
            ? "INSERT INTO app.return_request(order_id,order_item_id,quantity,reason_code) VALUES(@order,@source,1,'other')"
            : "INSERT INTO app.return_request(reuse_transaction_id,quantity,reason_code) VALUES(@source,1,'other')";

        foreach (var source in sources)
        {
            // Refuse to consume a source already used by genuine active lifecycle provenance.
            await using (var c = await open())
            await using (var tx = await c.BeginTransactionAsync())
            {
                await using var q = await Command(c, tx, source, "SELECT count(*) FROM app.acquisition_transition WHERE source_mode=@mode AND source_id=@source AND state<>'cancelled'");
                if ((long)(await q.ExecuteScalarAsync())! != 0) throw new Exception("Selected source already has active provenance; no fixture inserted.");
                await tx.RollbackAsync();
            }
            // Both denial while committed and allowance after release; all statements roll back.
            await using (var c = await open())
            await using (var tx = await c.BeginTransactionAsync())
            {
                await using var create = await Command(c, tx, source, insert);
                var id = (Guid)(await create.ExecuteScalarAsync())!;
                await tx.SaveAsync("refund_probe");
                try
                {
                    await using var q = await Command(c, tx, source, Refund(source)); await q.ExecuteNonQueryAsync();
                    throw new Exception("Refund resolution accepted with committed provenance.");
                }
                catch (PostgresException e) when (e.SqlState == "23514" && e.MessageText == "Acquisition quantity or return/refund eligibility changed")
                { await tx.RollbackAsync("refund_probe"); checks.Add(source.Mode + ":refund blocked while committed"); }
                await using (var q = await Command(c, tx, source, "UPDATE app.acquisition_transition SET state='cancelled' WHERE id=@id"))
                { q.Parameters.AddWithValue("id", id); await q.ExecuteNonQueryAsync(); }
                await tx.SaveAsync("released_probe");
                await using (var q = await Command(c, tx, source, Refund(source))) await q.ExecuteNonQueryAsync();
                checks.Add(source.Mode + ":refund allowed after release (rollback only)");
                await tx.RollbackAsync("released_probe");
                await using (var q = await Command(c, tx, source, Return(source))) await q.ExecuteNonQueryAsync();
                checks.Add(source.Mode + ":return allowed after release (rollback only)");
                await tx.RollbackAsync();
            }

            foreach (var contender in new[] { "quantity", "duplicate", "return", "refund" })
            {
                await using var a = await open(); await using var b = await open(); await using var observer = await open();
                await using var first = await a.BeginTransactionAsync(); await using var second = await b.BeginTransactionAsync();
                var request = Guid.NewGuid(); Guid? committed = null;
                NpgsqlCommand? competing = null; Task<object?>? attempt = null;
                bool firstFinished = false, secondFinished = false;
                try
                {
                    await using (var q = await Command(a, first, source, insert, request)) committed = (Guid)(await q.ExecuteScalarAsync())!;
                    var sql = contender == "return" ? Return(source) : contender == "refund" ? Refund(source) : insert;
                    // Poolers can expose a synthetic protocol ProcessID; observe the real transaction backend.
                    await using var backend = new NpgsqlCommand("SELECT pg_backend_pid()", b, second);
                    var backendPid = (int)(await backend.ExecuteScalarAsync())!;
                    competing = await Command(b, second, source, sql, contender == "duplicate" ? request : Guid.NewGuid());
                    attempt = competing.ExecuteScalarAsync();
                    bool waited = false;
                    for (var tries = 0; tries < 40 && !attempt.IsCompleted; tries++)
                    {
                        await using var observe = new NpgsqlCommand("SELECT wait_event_type='Lock' FROM pg_stat_activity WHERE pid=@pid", observer);
                        observe.Parameters.AddWithValue("pid", backendPid);
                        waited = await observe.ExecuteScalarAsync() is true;
                        if (waited) break;
                        await Task.Delay(50);
                    }
                    if (!waited) throw new Exception("Competing database session was not observed waiting for the shared lock.");
                    await first.CommitAsync();
                    firstFinished = true;
                    try { await attempt; throw new Exception("Incompatible competing writer unexpectedly succeeded: " + contender); }
                    catch (PostgresException e) when (e.SqlState is "23514" or "23505")
                    {
                        if (e.SqlState == "23514" && e.MessageText is not ("Acquisition unavailable or quantity exhausted" or "Acquisition quantity or return/refund eligibility changed")) throw;
                        checks.Add(source.Mode + ":concurrent " + contender + " waits then rejects " + e.SqlState);
                        Console.WriteLine("PASS " + checks[^1]);
                    }
                    await second.RollbackAsync();
                    secondFinished = true;
                }
                catch (Exception error)
                {
                    Console.Error.WriteLine("FAIL extended " + source.Mode + "/" + contender + ": " + error.Message);
                    throw;
                }
                finally
                {
                    // Drain/cancel the in-flight contender before issuing rollback on its connection.
                    // Preserve an original test failure instead of masking it with a busy-connection error.
                    if (attempt is not null)
                    {
                        if (!attempt.IsCompleted) competing!.Cancel();
                        try { await attempt; } catch (Exception) { /* Original outcome handled above. */ }
                    }
                    if (competing is not null) await competing.DisposeAsync();
                    // Release only our explicitly marked pending fixture. It remains for guarded MCP cleanup.
                    if (!firstFinished) await first.RollbackAsync();
                    if (!secondFinished) await second.RollbackAsync();
                    if (committed.HasValue)
                    {
                        await using var cleanup = await open(); await using var tx = await cleanup.BeginTransactionAsync();
                        await using var q = await Command(cleanup, tx, source,
                            "UPDATE app.acquisition_transition SET state='cancelled' WHERE id=@id AND state='pending' AND source_snapshot->>'testRun'=@marker");
                        q.Parameters.AddWithValue("id", committed.Value); q.Parameters.AddWithValue("marker", marker);
                        await q.ExecuteNonQueryAsync(); await tx.CommitAsync();
                    }
                }
            }
        }
        await File.WriteAllTextAsync(Path.Combine(output, "lifecycle-extended-results.json"), JsonSerializer.Serialize(new { marker, checks, requiresAdministrativeFixtureCleanup = true }, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(JsonSerializer.Serialize(new { checks, cleanupMarker = marker, boundary = "Restricted database-role integration, not authenticated HTTP acceptance" }));
        Console.WriteLine("PASS extended refund/return and eight actual competing-writer schedules; marked journal fixture cleanup is still required.");
    }
}
