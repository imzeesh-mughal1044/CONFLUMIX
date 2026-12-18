using System.Net.Http.Json;
using System.Reflection;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class HavenAnalyticsDatabaseChecks
{
    public static async Task Run()
    {
        using var manifest=JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("HAVEN_TEST_MANIFEST")??".tmp/haven-live-manifest.json"));
        var ids=manifest.RootElement.GetProperty("organizations").EnumerateArray().Select(x=>x.GetProperty("id").GetGuid()).ToArray();
        if(ids.Length!=2)throw new Exception("Two labelled organization fixtures required");
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();
        await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="SELECT NOT rolsuper AND NOT rolbypassrls AND pg_has_role(current_user,'conflumix_app','MEMBER') FROM pg_roles WHERE rolname=current_user";
        if(await q.ExecuteScalarAsync() is not true)throw new Exception("Restricted runtime connection required");
        var owners=new List<Guid>();foreach(var id in ids){q.CommandText="SELECT created_by FROM app.organization WHERE id=@id AND (name LIKE 'HAVEN acceptance %' OR name LIKE 'HAVEN G2 acceptance %')";q.Parameters.Clear();q.Parameters.AddWithValue("id",id);owners.Add((Guid)(await q.ExecuteScalarAsync())!);}
        q.CommandText="SELECT id FROM ref.category WHERE mode='haven' AND is_active ORDER BY name LIMIT 1";q.Parameters.Clear();var category=(Guid)(await q.ExecuteScalarAsync())!;
        var resource=Guid.NewGuid();var need=Guid.NewGuid();var claim1=Guid.NewGuid();var claim2=Guid.NewGuid();
        q.CommandText="""
            SELECT set_config('app.haven_actor',@actor,true);
            INSERT INTO app.donation_resource(id,donor_user_id,donor_organization_id,category_id,title,slug,description,condition,total_quantity,available_quantity,unit,donor_type,status,created_at)
            VALUES(@resource,@owner,@org,@category,'ROLLBACK-ONLY analytics fixture',@slug,'Never committed or publicly available','good_functional',10,6,'item','organization','active','2026-12-01T00:00:00Z');
            INSERT INTO app.donation_need(id,requester_user_id,organization_id,category_id,title,description,intended_use,quantity_required,quantity_fulfilled,unit,status,client_request_id,cause,resource_name,beneficiaries,handover_requirement,locality_id)
            VALUES(@need,@owner,@org,@category,'ROLLBACK-ONLY need','Never committed analytical need','Technical calculation test',10,0,'item','published',@need,'Education','Desks','Test groups','Collect by arrangement',(SELECT id FROM ref.locality WHERE is_active ORDER BY id LIMIT 1));
            INSERT INTO app.donation_claim(id,resource_id,claimant_user_id,organization_id,requested_quantity,intended_use,status,created_at,decided_at)
            VALUES(@claim1,@resource,@receiver,@org2,2,'ROLLBACK-ONLY','completed','2026-12-01T00:00:00Z','2026-12-02T00:00:00Z'),
             (@claim2,@resource,@receiver,@org2,2,'ROLLBACK-ONLY','approved','2026-12-01T00:00:00Z','2026-12-02T00:00:00Z');
            INSERT INTO app.donation_allocation(resource_id,claim_id,need_id,quantity,status)
            VALUES(@resource,@claim1,@need,2,'handed_over'),(@resource,@claim2,@need,2,'reserved');
            INSERT INTO app.donation_handover(resource_id,claim_id,donor_user_id,receiver_user_id,organization_id,quantity,method,status,created_at,completed_at)
            VALUES(@resource,@claim1,@owner,@receiver,@org2,2,'test-only','completed','2026-12-01T00:00:00Z','2026-12-03T00:00:00Z'),
             (@resource,@claim2,@owner,@receiver,@org2,2,'test-only','ready','2026-12-01T00:00:00Z',NULL);
            """;
        q.Parameters.AddWithValue("actor",owners[0].ToString("D"));q.Parameters.AddWithValue("owner",owners[0]);q.Parameters.AddWithValue("receiver",owners[1]);q.Parameters.AddWithValue("org",ids[0]);q.Parameters.AddWithValue("org2",ids[1]);q.Parameters.AddWithValue("category",category);q.Parameters.AddWithValue("resource",resource);q.Parameters.AddWithValue("slug","rollback-"+resource.ToString("N"));q.Parameters.AddWithValue("need",need);q.Parameters.AddWithValue("claim1",claim1);q.Parameters.AddWithValue("claim2",claim2);
        await q.ExecuteNonQueryAsync();
        var source=typeof(HavenProfileRules).Assembly.GetType("Conflumix.Api.HavenAnalyticsSource")!.GetMethod("Read",BindingFlags.Static|BindingFlags.NonPublic)!;
        var task=(Task<Dictionary<string,List<JsonElement>>>)source.Invoke(null,[c,tx,ids[0],CancellationToken.None])!;var payload=await task;
        using var http=new HttpClient{Timeout=TimeSpan.FromSeconds(30)};
        using var response=await http.PostAsJsonAsync("http://127.0.0.1:8000/v1/haven/organization-dashboard",payload);response.EnsureSuccessStatusCode();
        var result=await response.Content.ReadFromJsonAsync<JsonElement>();
        void Check(bool good,string label){if(!good)throw new Exception(label);}
        Check(result.GetProperty("resourceCount").GetInt32()==1,"Source resource grain");
        Check(result.GetProperty("activeNeedCount").GetInt32()==1,"Active need population");
        Check(result.GetProperty("unmatchedNeedCount").GetInt32()==1,"Recorded unmatched need");
        Check(result.GetProperty("completedHandoverCount").GetInt32()==1,"Completed count");
        Check(result.GetProperty("completionRate").GetDouble()==50,"Eligible handover denominator");
        Check(result.GetProperty("meanFulfilmentHours").GetDouble()==48,"Mean duration");
        Check(result.GetProperty("medianFulfilmentHours").GetDouble()==48,"Median duration");
        Check(result.GetProperty("allocationGroups")[0].GetProperty("allocationPercentage").GetDouble()==25,"Compatible allocation denominator");
        Check(result.GetProperty("allocationGroups")[0].GetProperty("handedOver").GetDouble()==2,"Separate handed-over quantity");
        Check(result.GetProperty("contributionCategories")[0].GetProperty("value").GetInt32()==1,"Completed category counts");
        Check(result.GetProperty("estimatedContributionValue").ValueKind==JsonValueKind.Null,"No invented financial value");
        await tx.RollbackAsync();Console.WriteLine("HAVEN actual SQL extraction -> FastAPI: 11 populated numerical assertions passed. All synthetic operational rows rolled back; no fulfillment claimed or retained.");
    }
}
