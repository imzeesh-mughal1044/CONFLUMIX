#nullable enable
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class ProfileReadDatabaseChecks
{
    public static async Task Run()
    {
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="SET TRANSACTION READ ONLY;SELECT current_user";
        if((string)(await q.ExecuteScalarAsync())! != "conflumix_api_login")throw new Exception("Restricted role required");
        q.CommandText="SELECT owner_user_id,solver_user_id,proposal_id FROM app.task_assignment ORDER BY assigned_at LIMIT 1";
        Guid owner,solver,proposal;await using(var r=await q.ExecuteReaderAsync()){if(!await r.ReadAsync())throw new Exception("Existing assignment required");owner=r.GetGuid(0);solver=r.GetGuid(1);proposal=r.GetGuid(2);}
        var source=File.ReadAllText("apps/api/ForgeProfileEndpoints.cs");int queries=0,scopes=0;
        foreach(Match match in Regex.Matches(source,"q.CommandText=\\$*\"\"\"([\\s\\S]*?)\"\"\";"))
        {
            var sql=match.Groups[1].Value.Trim().Replace("{{ForgeTaskSkills.CoverageMatchSql}}",Conflumix.Api.ForgeTaskSkills.CoverageMatchSql);if(!sql.StartsWith("SELECT")&&!sql.StartsWith("WITH tasks")&&!sql.StartsWith("WITH solver_feedback"))continue;
            queries++;
            foreach(var actor in new[]{owner,solver,Guid.NewGuid()})
            foreach(var publisher in new[]{true,false})
            {
                q.Parameters.Clear();q.CommandText=sql;q.Parameters.AddWithValue("id",actor);q.Parameters.AddWithValue("viewer",actor);q.Parameters.AddWithValue("proposal",proposal);q.Parameters.AddWithValue("publisher",publisher);q.Parameters.AddWithValue("role",publisher?"publisher":"solver");
                var result=await q.ExecuteScalarAsync();if(result is string json && sql.Contains("jsonb_build_object")){var value=JsonSerializer.Deserialize<JsonElement>(json);if(value.TryGetProperty("recent",out _)&&actor!=owner&&actor!=solver&&value.GetProperty("proposals").GetInt64()!=0)throw new Exception("Unrelated studio activity exposed");if(value.TryGetProperty("categories",out _)&&(value.TryGetProperty("email",out _)||value.TryGetProperty("phone",out _)||value.TryGetProperty("whatsapp",out _)))throw new Exception("Private contact fields exposed in professional card");}
                if(sql.Contains("WHERE p.id=@proposal")&&actor!=owner&&actor!=solver&&result is not null)throw new Exception("Foreign professional profile exposed");
                scopes++;
            }
        }
        if(queries!=5)throw new Exception($"Expected five production profile SELECT statements, got {queries}");
        await tx.RollbackAsync();Console.WriteLine($"PASS: {queries} actual profile/studio/professional SQL statements across {scopes} participant/foreign/role scopes. Read-only restricted connection; no HTTP authentication claimed.");
    }
}
