#nullable enable
using System.Reflection;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class ForgeCategoryChecks
{
    public static async Task Run()
    {
        var config = new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var connection = new NpgsqlConnection(config.GetConnectionString("Conflumix"));
        await connection.OpenAsync();
        await using var tx = await connection.BeginTransactionAsync();
        await using var q = connection.CreateCommand(); q.Transaction = tx;
        q.CommandText = "SELECT id FROM app.app_user WHERE status='active' ORDER BY id LIMIT 2";
        var users = new List<Guid>(); await using (var r = await q.ExecuteReaderAsync()) while (await r.ReadAsync()) users.Add(r.GetGuid(0));
        if (users.Count < 2) throw new Exception("Two existing identities required for rollback test");
        q.CommandText = "SELECT id FROM ref.skill WHERE is_active ORDER BY id LIMIT 1";
        var skill = (Guid)(await q.ExecuteScalarAsync())!;
        var input = new TaskWriteInput("Category selection rollback check", "software-development", [skill.ToString()], "Isolated task fixture that is never committed.", "Saved category and field values", ["C# experience"], "Submit a link", "fixed", 2000.25m, "PKR", DateTimeOffset.UtcNow.AddDays(10), "1–3 days", "intermediate", "remote", "draft", null)
        { CategoryFields = new() { ["field-0"] = System.Text.Json.JsonSerializer.SerializeToElement("Desktop application"), ["field-1"] = System.Text.Json.JsonSerializer.SerializeToElement("C#") }, CompensationConditions = "Fixed agreed scope" };
        async Task<object?> Call(string method, params object?[] args)
        {
            var target=typeof(TaskEndpoints).GetMethod(method, BindingFlags.NonPublic | BindingFlags.Static)!;
            var supplied=target.GetParameters().Select((parameter,index)=>index<args.Length?args[index]:parameter.HasDefaultValue?parameter.DefaultValue:throw new Exception("Missing required test argument")).ToArray();
            var task = (Task)target.Invoke(null, supplied)!;
            await task; return task.GetType().GetProperty("Result")!.GetValue(task);
        }
        var ct = CancellationToken.None;
        var references = await Call("ResolveReferences", connection, tx, input, ct);
        var slug = "category-rollback-" + Guid.NewGuid().ToString("N");
        var draft = (TaskDto)(await Call("WriteTask", connection, tx, null, users[0], slug, "draft", input, references, ct))!;
        void Check(bool condition) { if (!condition) throw new Exception("FORGE category persistence regression"); }
        Check(draft.CategorySlug == "software-development" && draft.CategoryFields!["field-1"].GetString() == "C#" && draft.Status == "draft");
        var published = (TaskDto)(await Call("WriteTask", connection, tx, draft, users[0], slug, "published", input, references, ct))!;
        Check(published.Id == draft.Id && published.CategoryId == draft.CategoryId && published.Status == "published");
        var restored = (TaskDto)(await Call("ReadTask", connection, tx, draft.Id, users[0], ct, false))!;
        Check(restored.CategorySlug == "software-development" && restored.CategoryFields!["field-0"].GetString() == "Desktop application");
        Check(await Call("ReadTask", connection, tx, draft.Id, users[1], ct, false) is null);
        var editedInput = input with { CategoryId = "web-development" };
        var editedReferences = await Call("ResolveReferences", connection, tx, editedInput, ct);
        var edited = (TaskDto)(await Call("WriteTask", connection, tx, restored, users[0], slug, "published", editedInput, editedReferences, ct))!;
        Check(edited.Id == draft.Id && edited.CategorySlug == "web-development" && edited.Version > published.Version);
        await tx.RollbackAsync();
        await using var post = connection.CreateCommand(); post.CommandText = "SELECT count(*) FROM app.task WHERE id=@id"; post.Parameters.AddWithValue("id", draft.Id);
        Check((long)(await post.ExecuteScalarAsync())! == 0);
        Console.WriteLine("PASS: actual reference resolver/task writer/owner-scoped reader preserve category and category fields through draft, publish and edit; foreign owner excluded; fixture removed by rollback. Helper integration, not authenticated HTTP acceptance.");
    }
}
