using System.Data;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Conflumix.Api;
using Npgsql;

// Preparation runner, NOT full transactional equivalence. No API host, background
// workers, provider clients, schema provisioning, User Secrets or hosted fallback.
if (args.SequenceEqual(new[] { "--isolation-self-test" }))
{
    await WorkerObservabilityChecks.Run();
    Console.WriteLine($"PASS {PostgresIsolation.SelfTest()} offline isolation configuration checks; no PostgreSQL test claimed.");
    return;
}
if (args.Length != 1 || args[0] is not ("--preflight" or "--baseline-rollback"))
{
    Console.Error.WriteLine("Use --isolation-self-test, --preflight or --baseline-rollback. Requires explicitly provisioned synthetic PostgreSQL via CONFLUMIX_ISOLATED_POSTGRES. No hosted fallback.");
    Environment.ExitCode = 2; return;
}
try
{
    using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
    var ct = deadline.Token;
    await using var c = await PostgresIsolation.Open(ct);
    // Real evaluator requires a nonempty, independently reviewed synthetic seed.
    await using (var preflight = await c.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct))
    {
        await using (var context = new NpgsqlCommand("SET TRANSACTION READ ONLY;SELECT set_config('app.haven_matching','on',true),set_config('app.haven_public','on',true)", c, preflight)) await context.ExecuteNonQueryAsync(ct);
        await using var count = new NpgsqlCommand("SELECT count(*) FROM app.donation_need WHERE status IN ('published','approved','matched','allocated') AND published_at IS NOT NULL AND quantity_required>quantity_fulfilled AND app.haven_public_organization_eligible(organization_id)", c, preflight);
        if ((long)(await count.ExecuteScalarAsync(ct))! < 2) throw new InvalidOperationException("At least two synthetic eligible published need fixtures are required; empty-schema success is forbidden.");
        await preflight.RollbackAsync(ct);
    }
    Console.WriteLine(JsonSerializer.Serialize(new { preflight = "PASS", serverVersion = c.PostgreSqlVersion.ToString(), isolated = true, fullEquivalence = "NOT_EXECUTED" }));
    if (args[0] == "--preflight") return;

    var run = typeof(HavenMatchingRules).Assembly.GetType("Conflumix.Api.HavenMatchingService", true)!
        .GetMethod("Run", BindingFlags.Static | BindingFlags.NonPublic)!;
    async Task<string> Digest(NpgsqlTransaction tx)
    {
        // Complete stored rows, deterministic ordering: used only for rollback equality.
        // New UUIDs/timestamps are NOT normalized into a false cross-version equivalence.
        await using var q = new NpgsqlCommand("""
            SELECT jsonb_build_object(
              'opportunities',(SELECT coalesce(jsonb_agg(to_jsonb(o) ORDER BY o.id),'[]') FROM (SELECT * FROM app.haven_listing_opportunity ORDER BY id LIMIT 257) o),
              'native',(SELECT coalesce(jsonb_agg(to_jsonb(m) ORDER BY m.id),'[]') FROM (SELECT * FROM app.donation_match ORDER BY id LIMIT 257) m),
              'notifications',(SELECT coalesce(jsonb_agg(to_jsonb(n) ORDER BY n.id),'[]') FROM (SELECT * FROM app.notification ORDER BY id LIMIT 257) n),
              'state',(SELECT coalesce(jsonb_agg(to_jsonb(s)),'[]') FROM app.haven_matching_state s))::text
            """, c, tx);
        var json = (string)(await q.ExecuteScalarAsync(ct))!;
        if (json.Length > 4 * 1024 * 1024) throw new InvalidOperationException("Synthetic state exceeds baseline evidence bound.");
        using var state = JsonDocument.Parse(json);
        if (state.RootElement.EnumerateObject().Any(p => p.Value.GetArrayLength() > 256))
            throw new InvalidOperationException("Synthetic state exceeds baseline row bound; no truncated comparison accepted.");
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
    }
    async Task<string> ReadDigest()
    {
        await using var read = await c.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct);
        await using (var actor = new NpgsqlCommand("SET TRANSACTION READ ONLY;SELECT set_config('app.haven_matching','on',true),set_config('app.haven_public','on',true)", c, read)) await actor.ExecuteNonQueryAsync(ct);
        var value = await Digest(read); await read.RollbackAsync(ct); return value;
    }
    var initial = await ReadDigest();
    for (var sample = 1; sample <= 3; sample++)
    {
        int commands = 0; double clientMs = 0;
        using var meter = new MeterListener();
        meter.InstrumentPublished = (instrument, listener) => { if (instrument.Meter.Name == "Npgsql" && instrument.Name == "db.client.operation.duration") listener.EnableMeasurementEvents(instrument); };
        meter.SetMeasurementEventCallback<double>((_, seconds, _, _) => { commands++; clientMs += seconds * 1000; });
        meter.Start(); var watch = Stopwatch.StartNew();
        await using (var tx = await c.BeginTransactionAsync(IsolationLevel.RepeatableRead, ct))
        {
            var result = await (Task<bool>)run.Invoke(null, new object[] { c, tx, ct })!;
            if (!result) throw new InvalidOperationException("Unexpected competing evaluator; no retry.");
            var wallMs = watch.Elapsed.TotalMilliseconds; meter.Dispose();
            // Always roll back. This does not test confirmed commit, concurrency or notifications delivery.
            await tx.RollbackAsync(ct);
            Console.WriteLine(JsonSerializer.Serialize(new { sample, wallMs, commands, clientMs, sqlStatements = (int?)null,
                networkRoundTrips = (int?)null, outcome = "rolled_back", fullEquivalence = "NOT_EXECUTED" }));
        }
        if (await ReadDigest() != initial) throw new InvalidOperationException("Stored matching state changed after rollback.");
    }
    Console.WriteLine("PASS three isolated baseline rollback samples and stored-state restoration; full mutation/concurrency and cross-version equivalence remain separate gates.");
}
catch (Exception error)
{
    // Never print exception messages, SQL, connection strings or synthetic record bodies.
    Console.Error.WriteLine(JsonSerializer.Serialize(new { result = "BLOCKED_OR_FAILED", category = error.GetType().Name }));
    Environment.ExitCode = 1;
}
