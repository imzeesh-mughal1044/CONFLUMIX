using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Text.Json;

// Read-only pre/postflight. Never runs a migration or creates marketplace records.
var config = new ConfigurationBuilder()
    .AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e")
    .AddEnvironmentVariables().Build();
var connectionString = config.GetConnectionString("Conflumix");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.WriteLine("BLOCKED: Configure the restricted API connection in local User Secrets.");
    return 2;
}
try
{
    await using var connection = new NpgsqlConnection(connectionString);
    await connection.OpenAsync();
    await using var transaction = await connection.BeginTransactionAsync();
    await using var command = connection.CreateCommand();
    command.Transaction = transaction;
    command.CommandText = "SET TRANSACTION READ ONLY";
    await command.ExecuteNonQueryAsync();
    var checks = new Dictionary<string,string>
    {
        ["runtime_role"] = "SELECT current_user AS role",
        ["reference_types"] = "SELECT code FROM ref.notification_type WHERE code IN ('proposal_received','proposal_selected','proposal_rejected','proposal_withdrawn') ORDER BY code",
        ["persisted_counts"] = "SELECT type_code,count(*) AS total,count(*) FILTER(WHERE read_at IS NULL) AS unread FROM app.notification WHERE type_code LIKE 'proposal_%' GROUP BY type_code ORDER BY type_code",
        ["duplicate_groups"] = "SELECT count(*) AS groups FROM (SELECT 1 FROM app.notification WHERE type_code LIKE 'proposal_%' GROUP BY recipient_user_id,type_code,entity_type,entity_id HAVING count(*)>1) d",
        ["invalid_recipient_or_source"] = """
            SELECT n.id,n.type_code FROM app.notification n
            LEFT JOIN app.task_proposal p ON n.entity_type='task_proposal' AND n.entity_id=p.id
            LEFT JOIN app.task t ON t.id=p.task_id
            LEFT JOIN app.task_assignment a ON n.entity_type='task_assignment' AND n.entity_id=a.id
            WHERE n.type_code IN ('proposal_received','proposal_selected','proposal_rejected','proposal_withdrawn')
            AND (CASE n.type_code
                WHEN 'proposal_received' THEN p.id IS NOT NULL AND n.recipient_user_id=t.owner_user_id
                WHEN 'proposal_selected' THEN a.id IS NOT NULL AND n.recipient_user_id=a.solver_user_id
                WHEN 'proposal_rejected' THEN p.id IS NOT NULL AND n.recipient_user_id=p.solver_user_id
                WHEN 'proposal_withdrawn' THEN p.id IS NOT NULL AND n.recipient_user_id=t.owner_user_id
                END) IS DISTINCT FROM true
            """
    };
    var integrityValid = true;
    foreach (var check in checks)
    {
        command.CommandText = check.Value;
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<Dictionary<string,object?>>();
        while (await reader.ReadAsync())
        {
            var row = new Dictionary<string,object?>();
            for (var i=0;i<reader.FieldCount;i++) row[reader.GetName(i)] = reader.IsDBNull(i)?null:reader.GetValue(i);
            rows.Add(row);
        }
        Console.WriteLine($"{check.Key}={JsonSerializer.Serialize(rows)}");
        if (check.Key == "invalid_recipient_or_source" && rows.Count != 0) integrityValid = false;
        if (check.Key == "duplicate_groups" && Convert.ToInt64(rows[0]["groups"]) != 0) integrityValid = false;
    }
    command.CommandText = "SELECT count(*) FROM ref.notification_type WHERE code IN ('proposal_received','proposal_selected','proposal_rejected','proposal_withdrawn')";
    var referenceComplete = (long)(await command.ExecuteScalarAsync())! == 4;
    // History is deliberately last: restricted roles normally lack access.
    try
    {
        command.CommandText = "SELECT version FROM supabase_migrations.schema_migrations WHERE name='forge_proposal_notification_types' ORDER BY version DESC LIMIT 1";
        Console.WriteLine($"migration_version={await command.ExecuteScalarAsync() ?? "absent"}");
    }
    catch (PostgresException error) when (error.SqlState == "42501")
    {
        Console.WriteLine("migration_history=BLOCKED (42501); maintainer verification required");
    }
    await transaction.RollbackAsync();
    Console.WriteLine(integrityValid ? "stored_recipient_duplicate_integrity=PASS" : "stored_recipient_duplicate_integrity=FAIL");
    Console.WriteLine(referenceComplete ? "reference_postflight=PASS" : "reference_postflight=BLOCKED (missing controlled types)");
    Console.WriteLine("Read-only evidence only; authenticated event generation and isolation are not certified by this check.");
    return !integrityValid ? 1 : referenceComplete ? 0 : 2;
}
catch (PostgresException error) { Console.WriteLine($"Database check failed: SQLSTATE {error.SqlState}"); return 1; }
catch (Exception error) { Console.WriteLine($"Check unavailable: {error.GetType().Name}"); return 1; }
