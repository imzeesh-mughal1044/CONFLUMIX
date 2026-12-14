#nullable enable
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Text.Json;

static class FeedbackDatabaseChecks
{
    public static async Task Run()
    {
        try
        {
            var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
            await using var connection=new NpgsqlConnection(config.GetConnectionString("Conflumix"));
            await connection.OpenAsync();await using var tx=await connection.BeginTransactionAsync();
            await using var command=connection.CreateCommand();command.Transaction=tx;
            command.CommandText="SET TRANSACTION READ ONLY; SELECT current_user;";
            if((string)(await command.ExecuteScalarAsync())! != "conflumix_api_login")throw new Exception("Restricted role required");
            command.CommandText="SELECT task_id,owner_user_id,solver_user_id FROM app.task_assignment ORDER BY assigned_at,id";
            var assignments=new List<(Guid Task,Guid Owner,Guid Solver)>();
            await using(var reader=await command.ExecuteReaderAsync())while(await reader.ReadAsync())assignments.Add((reader.GetGuid(0),reader.GetGuid(1),reader.GetGuid(2)));
            int scopes=0;
            foreach(var assignment in assignments)
            foreach(var actor in new[]{assignment.Owner,assignment.Solver,Guid.NewGuid()})
            {
                command.Parameters.Clear();command.Parameters.AddWithValue("task",assignment.Task);command.Parameters.AddWithValue("actor",actor);
                command.CommandText=TaskFeedbackSql.Visible;
                var actual=new HashSet<Guid>();
                await using(var reader=await command.ExecuteReaderAsync())while(await reader.ReadAsync())
                {
                    var row=JsonSerializer.Deserialize<JsonElement>(reader.GetString(0));
                    if(!row.GetProperty("isOwn").GetBoolean() && row.GetProperty("status").GetString()!="published")throw new Exception("Unpublished received content exposed");
                    if(!row.TryGetProperty("authorName",out _)||!row.TryGetProperty("createdAt",out _))throw new Exception("Feedback author/time missing");
                    actual.Add(row.GetProperty("id").GetGuid());
                }
                command.CommandText="SELECT id FROM app.review WHERE task_id=@task AND mode='forge' AND ((author_user_id=@owner AND subject_user_id=@solver) OR (author_user_id=@solver AND subject_user_id=@owner)) AND (author_user_id=@actor OR (subject_user_id=@actor AND status='published'))";
                command.Parameters.AddWithValue("owner",assignment.Owner);command.Parameters.AddWithValue("solver",assignment.Solver);
                var expected=new HashSet<Guid>();
                await using(var reader=await command.ExecuteReaderAsync())while(await reader.ReadAsync())expected.Add(reader.GetGuid(0));
                if(!actual.SetEquals(expected))throw new Exception("Feedback scope mismatch");
                command.CommandText=TaskFeedbackSql.PendingReceivedCount;
                var count=(long)(await command.ExecuteScalarAsync())!;
                command.CommandText="SELECT count(*) FROM app.review WHERE task_id=@task AND mode='forge' AND subject_user_id=@actor AND status='pending' AND ((author_user_id=@owner AND subject_user_id=@solver) OR (author_user_id=@solver AND subject_user_id=@owner))";
                if(count!=(long)(await command.ExecuteScalarAsync())!)throw new Exception("Received pending count mismatch");
                if(actor!=assignment.Owner&&actor!=assignment.Solver&&(actual.Count!=0||count!=0))throw new Exception("Foreign feedback exposed");
                scopes++;
            }
            int accountTabs=0;
            foreach(var actor in assignments.SelectMany(a=>new[]{a.Owner,a.Solver}).Append(Guid.NewGuid()).Distinct())
            {
                command.Parameters.Clear();command.Parameters.AddWithValue("actor",actor);command.CommandText=TaskFeedbackSql.AccountSummary;
                var summary=JsonSerializer.Deserialize<JsonElement>((string)(await command.ExecuteScalarAsync())!);
                command.Parameters.AddWithValue("offset",0);
                foreach(var tab in new[]{"received","submitted","pending"})
                {
                    command.CommandText=TaskFeedbackSql.AccountItems(tab);int count=0;
                    await using(var reader=await command.ExecuteReaderAsync())while(await reader.ReadAsync())
                    {
                        var row=JsonSerializer.Deserialize<JsonElement>(reader.GetString(0));count++;
                        if(tab=="received"&&row.GetProperty("status").GetString()!="published")throw new Exception("Account received pending content exposed");
                        if(tab=="pending"&&row.TryGetProperty("comment",out _))throw new Exception("Eligibility exposed review content");
                    }
                    if(count!=Math.Min(20,summary.GetProperty(tab).GetInt64()))throw new Exception("Account tab count mismatch");
                    accountTabs++;
                }
                command.Parameters["offset"].Value=200000;
                command.CommandText=TaskFeedbackSql.AccountItems("received");
                if(await command.ExecuteScalarAsync() is not null)throw new Exception("Feedback pagination failed");
            }
            await tx.RollbackAsync();
            Console.WriteLine($"PASS: production feedback SQL for {scopes} owner/solver/foreign workroom scopes and {accountTabs} account tabs, pending-content isolation, author/time, counts and pagination. READ ONLY; no moderation changes or authenticated HTTP claim.");
        }
        catch(Exception e)
        {
            Console.Error.WriteLine($"Feedback check failed ({e.GetType().Name}); configuration and private feedback omitted.");Environment.ExitCode=1;
        }
    }
}
