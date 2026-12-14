using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Net.Http.Json;
using System.Text.Json;

internal static class PendingDsDatabaseChecks
{
    public static async Task Run()
    {
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();
        await using var tx=await c.BeginTransactionAsync();
        await using var q=c.CreateCommand();q.Transaction=tx;q.CommandText="SET TRANSACTION READ ONLY; SELECT current_user;";
        if((string)(await q.ExecuteScalarAsync())! != "conflumix_api_login")throw new Exception("Restricted API role required");
        async Task<List<JsonElement>> Read(string sql){q.CommandText=sql;var rows=new List<JsonElement>();await using var r=await q.ExecuteReaderAsync();while(await r.ReadAsync())rows.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));return rows;}
        var live=await Read(TaskAnalyticsEndpoints.SkillAvailabilitySql);
        if(live.Any(x=>x.EnumerateObject().Any(p=>p.Name is not ("key" or "skill" or "profiles"))))throw new Exception("Private profile field leaked");
        // Inline relations exercise the complete production eligibility and
        // aggregation query. No temp tables, inserts or persistent users needed.
        var fixture="""
          WITH users AS (SELECT n AS id,CASE WHEN n=4 THEN 'suspended' WHEN n=5 THEN 'deleted' ELSE 'active' END AS status FROM generate_series(1,9) n),
          profiles AS (SELECT id AS user_id,id AS avatar_asset_id,'Fixture' AS full_name,CASE WHEN id=6 THEN '' ELSE '1234567' END AS phone,'City' AS city FROM users),
          assets AS (SELECT id,id AS owner_user_id,'profile_avatar' AS purpose,CASE WHEN id=7 THEN now() ELSE NULL END AS deleted_at FROM users),
          skills AS (SELECT '00000000-0000-0000-0000-000000000001'::uuid AS id,'SQL' AS name UNION ALL SELECT '00000000-0000-0000-0000-000000000002'::uuid,'Other'),
          roles AS (SELECT id AS user_id,CASE WHEN id=3 THEN 'publisher' ELSE 'solver' END AS role,
            CASE WHEN id=8 THEN '' ELSE 'Intro' END AS introduction,'1234567' AS whatsapp,
            ARRAY['00000000-0000-0000-0000-000000000001'::uuid] AS category_ids,'{}'::text[] AS custom_categories,
            CASE WHEN id=9 THEN '{}'::uuid[] WHEN id=1 THEN ARRAY['00000000-0000-0000-0000-000000000001'::uuid,'00000000-0000-0000-0000-000000000001'::uuid,'00000000-0000-0000-0000-000000000002'::uuid]
              ELSE ARRAY['00000000-0000-0000-0000-000000000001'::uuid] END AS skill_ids,
            CASE WHEN id=1 THEN ARRAY[' Data  Craft ','data craft','C++','C#','SQL'] ELSE '{}'::text[] END AS custom_skills FROM users),
          """;
        var sql=TaskAnalyticsEndpoints.SkillAvailabilitySql.Replace("WITH eligible AS",fixture+" eligible AS")
            .Replace("app.forge_role_profile","roles").Replace("app.user_profile","profiles").Replace("app.app_user","users").Replace("app.uploaded_asset","assets").Replace("ref.skill","skills");
        var rows=await Read(sql);var counts=rows.ToDictionary(x=>x.GetProperty("key").GetString()!,x=>x.GetProperty("profiles").GetInt32());
        var expected=new Dictionary<string,int>{{"ref:00000000-0000-0000-0000-000000000001",2},{"ref:00000000-0000-0000-0000-000000000002",1},{"custom:data craft",1},{"custom:c++",1},{"custom:c#",1},{"custom:sql",1}};
        if(counts.Count!=expected.Count||expected.Any(pair=>!counts.TryGetValue(pair.Key,out var value)||value!=pair.Value))throw new Exception("Distinct/eligible/custom skill counts differ");
        var tasks=await Read(TaskAnalyticsEndpoints.MarketplaceRowsSql(["t.published_at IS NOT NULL","t.status<>'draft'"]));
        var owned=await Read("SELECT jsonb_build_object('task',t.id,'owner',t.owner_user_id)::text FROM app.task t WHERE EXISTS(SELECT 1 FROM app.task_proposal p WHERE p.task_id=t.id AND p.status<>'draft') ORDER BY t.id LIMIT 1");
        q.Parameters.AddWithValue("actor",owned[0].GetProperty("owner").GetGuid());q.Parameters.AddWithValue("task",owned[0].GetProperty("task").GetGuid());
        var proposals=await Read(TaskAnalyticsEndpoints.ProposalRowsSql(true));q.Parameters.Clear();
        q.Parameters.AddWithValue("actor",Guid.NewGuid());q.Parameters.AddWithValue("task",Guid.NewGuid());
        if((await Read(TaskAnalyticsEndpoints.ProposalRowsSql(true))).Count!=0)throw new Exception("Unauthorized task comparison rows exposed");
        await tx.RollbackAsync();
        using var http=new HttpClient{Timeout=TimeSpan.FromSeconds(30)};
        using var response=await http.PostAsJsonAsync((config["Analytics:BaseUrl"]??"http://127.0.0.1:8000")+"/forge/insights",new {tasks,availability=live});response.EnsureSuccessStatusCode();
        var result=await response.Content.ReadFromJsonAsync<JsonElement>();
        if(result.GetProperty("skillAvailabilityState").GetString()!="available")throw new Exception("SQL availability was not delivered");
        foreach(var row in result.GetProperty("skills").EnumerateArray()){
            var key=row.GetProperty("key").GetString();var match=live.FirstOrDefault(x=>x.GetProperty("key").GetString()==key);
            var expectedProfiles=match.ValueKind==JsonValueKind.Undefined?0:match.GetProperty("profiles").GetInt32();
            if(row.GetProperty("profiles").GetInt32()!=expectedProfiles)throw new Exception("SQL/FastAPI profile counts differ");
            var ratio=row.GetProperty("demandToProfileRatio");
            if(expectedProfiles==0?ratio.ValueKind!=JsonValueKind.Null:Math.Abs(ratio.GetDouble()-row.GetProperty("value").GetDouble()/expectedProfiles)>1e-9)throw new Exception("Demand ratio differs");
        }
        using var comparisonResponse=await http.PostAsJsonAsync((config["Analytics:BaseUrl"]??"http://127.0.0.1:8000")+"/forge/proposal-summary",new {proposals,includeComparison=true});comparisonResponse.EnsureSuccessStatusCode();
        var comparison=await comparisonResponse.Content.ReadFromJsonAsync<JsonElement>();
        var eligible=proposals.Where(p=>p.GetProperty("submittedAt").ValueKind!=JsonValueKind.Null).ToDictionary(p=>p.GetProperty("id").GetString()!);
        var chartRows=comparison.GetProperty("compensationComparison");
        if(chartRows.GetArrayLength()!=eligible.Count)throw new Exception("Owner comparison count differs");
        foreach(var row in chartRows.EnumerateArray()){
            var original=eligible[row.GetProperty("proposalId").GetString()!];
            foreach(var pair in new[]{("offered","offeredAmount"),("requested","proposedCompensation"),("minimum","minimumAmount"),("preferred","preferredAmount"),("maximum","maximumAmount"),("negotiated","finalPrice"),("agreed","agreedAmount")}){
                var source=original.GetProperty(pair.Item2);var actual=row.GetProperty(pair.Item1);
                if(source.ValueKind==JsonValueKind.Null?actual.ValueKind!=JsonValueKind.Null:source.GetDecimal()!=actual.GetDecimal())throw new Exception("SQL/comparison precision differs");
            }
        }
        Console.WriteLine($"PASS: six exact skill-key counts across nine SQL fixture profiles; duplicates, custom namespaces, ineligible roles/accounts/profiles; live SQL/FastAPI counts and ratios; aggregate privacy and foreign task isolation. live_skill_groups={live.Count}. READ ONLY; no persisted fixtures.");
        Console.WriteLine($"PASS: {chartRows.GetArrayLength()} existing owner-scoped comparison rows, seven monetary fields each compared to persisted SQL values including decimal precision.");
    }
}
