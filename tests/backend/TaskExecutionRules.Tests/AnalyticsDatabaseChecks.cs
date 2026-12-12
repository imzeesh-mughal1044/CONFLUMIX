using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Net.Http.Json;
using System.Text.Json;

internal static class AnalyticsDatabaseChecks
{
    public static async Task Run()
    {
        try
        {
            var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
            await using var connection=new NpgsqlConnection(config.GetConnectionString("Conflumix"));
            await connection.OpenAsync();
            await using var transaction=await connection.BeginTransactionAsync();
            await using var command=connection.CreateCommand(); command.Transaction=transaction;
            command.CommandText="SET TRANSACTION READ ONLY; SELECT current_user;";
            if((string)(await command.ExecuteScalarAsync())! != "conflumix_api_login") throw new Exception("Restricted API role required");
            command.CommandText="SELECT task_id,owner_user_id,solver_user_id FROM app.task_assignment ORDER BY assigned_at,id LIMIT 1";
            Guid task,owner,solver;
            await using(var reader=await command.ExecuteReaderAsync())
            {
                if(!await reader.ReadAsync())throw new Exception("Existing assignment required");
                task=reader.GetGuid(0);owner=reader.GetGuid(1);solver=reader.GetGuid(2);
            }
            async Task<List<JsonElement>> ReadRows(string sql,Guid? actor=null,Guid? taskId=null)
            {
                command.Parameters.Clear();command.CommandText=sql;
                if(actor.HasValue)command.Parameters.AddWithValue("actor",actor.Value);
                if(taskId.HasValue)command.Parameters.AddWithValue("task",taskId.Value);
                var rows=new List<JsonElement>();
                await using var reader=await command.ExecuteReaderAsync();
                while(await reader.ReadAsync())rows.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
                return rows;
            }
            var solverRows=await ReadRows(TaskAnalyticsEndpoints.ProposalRowsSql(false),solver);
            var expected=await ReadRows("SELECT jsonb_build_object('id',id)::text FROM app.task_proposal WHERE solver_user_id=@actor AND status<>'draft'",solver);
            static HashSet<Guid> Ids(List<JsonElement> rows)=>rows.Select(row=>row.GetProperty("id").GetGuid()).ToHashSet();
            if(!Ids(solverRows).SetEquals(Ids(expected)))throw new Exception("Solver query scope mismatch");
            if((await ReadRows(TaskAnalyticsEndpoints.ProposalRowsSql(false),Guid.NewGuid())).Count!=0)throw new Exception("Foreign solver rows exposed");
            var ownerRows=await ReadRows(TaskAnalyticsEndpoints.ProposalRowsSql(true),owner,task);
            expected=await ReadRows("SELECT jsonb_build_object('id',p.id)::text FROM app.task_proposal p JOIN app.task t ON t.id=p.task_id WHERE p.task_id=@task AND t.owner_user_id=@actor AND p.status<>'draft'",owner,task);
            if(!Ids(ownerRows).SetEquals(Ids(expected)))throw new Exception("Owner query scope mismatch");
            if((await ReadRows(TaskAnalyticsEndpoints.ProposalRowsSql(true),solver,task)).Count!=0)throw new Exception("Foreign owner rows exposed");
            var clauses=new[]{"t.published_at IS NOT NULL","t.status IN ('published','receiving_proposals','under_review','solver_selected','in_progress','submitted','revision','completed','closed','expired')"};
            var market=await ReadRows(TaskAnalyticsEndpoints.MarketplaceRowsSql(clauses));
            var filtered=await ReadRows(TaskAnalyticsEndpoints.MarketplaceRowsSql([..clauses,"t.id=@task"]),taskId:task);
            if(!Ids(filtered).SetEquals(Ids(market.Where(row=>row.GetProperty("id").GetGuid()==task).ToList())))throw new Exception("Marketplace filter mismatch");
            await transaction.RollbackAsync();

            using var http=new HttpClient{Timeout=TimeSpan.FromSeconds(30)};
            var baseUrl=config["Analytics:BaseUrl"]??"http://127.0.0.1:8000";
            using var response=await http.PostAsJsonAsync(new Uri(new Uri(baseUrl),"/forge/proposal-summary"),new {proposals=solverRows});
            response.EnsureSuccessStatusCode();
            var summary=await response.Content.ReadFromJsonAsync<JsonElement>();
            var submitted=solverRows.Count(row=>row.GetProperty("submittedAt").ValueKind!=JsonValueKind.Null);
            if(summary.GetProperty("totalSubmitted").GetInt32()!=submitted)throw new Exception("Actual SQL/FastAPI contract mismatch");
            Console.WriteLine($"PASS: actual proposal SQL (solver, owner, foreign scopes), marketplace/filter SQL and FastAPI contract. solver_rows={solverRows.Count}; market_rows={market.Count}.");
            Console.WriteLine("READ ONLY; no fixtures/writes. SQL scoping is not authenticated HTTP/browser acceptance.");
        }
        catch(PostgresException e){Console.WriteLine($"Analytics SQL regression failed: SQLSTATE {e.SqlState}");Environment.ExitCode=1;}
        catch(Exception e){Console.WriteLine($"Analytics regression failed: {e.GetType().Name}");Environment.ExitCode=1;}
    }
}
