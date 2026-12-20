using Conflumix.Api;
using Npgsql;
using System.Data;
using System.Reflection;
using System.Text;
using System.Text.Json;

internal static class SystemAnalyticsAcceptance
{
    internal static async Task Run(bool matchingOnly=false)
    {
        var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Microsoft","UserSecrets","358379f0-303c-4c1f-93b2-43f9d9d8cb9e","secrets.json");
        using var settings=JsonDocument.Parse(await File.ReadAllTextAsync(path));
        var options=DatabaseConnectionPolicy.Options(settings.RootElement.GetProperty("ConnectionStrings:Conflumix").GetString()!,2,Environment.GetEnvironmentVariable("CONFLUMIX_TEST_TRANSACTION_POOL")=="true");
        await using var c=new NpgsqlConnection(options.ConnectionString);await c.OpenAsync();
        await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        // The existing organization identity gate uses SELECT FOR UPDATE. Its focused
        // diagnostic therefore uses a rollback-only transaction, not READ ONLY.
        await using(var q=new NpgsqlCommand((matchingOnly?"":"SET TRANSACTION READ ONLY; ")+"SELECT set_config('app.haven_public','on',true)",c,tx))await q.ExecuteNonQueryAsync();
        Guid need,org,actor;
        await using(var q=new NpgsqlCommand("SELECT id,organization_id,requester_user_id FROM app.donation_need WHERE id='6af9ff68-1c1d-446c-adfd-f617d98b70fc'::uuid",c,tx))
        await using(var r=await q.ExecuteReaderAsync()){if(!await r.ReadAsync())throw new Exception("Approved existing need unavailable");need=r.GetGuid(0);org=r.GetGuid(1);actor=r.GetGuid(2);}
        await using(var q=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true),set_config('app.lifecycle_actor',@actor,true),set_config('app.haven_public','off',true)",c,tx)){q.Parameters.AddWithValue("actor",actor.ToString());await q.ExecuteNonQueryAsync();}
        var jobs=new List<(string Name,string Path,object Payload)>();
        async Task<object?> Invoke(Type type,string name,params object?[] args)
        {
            var method=type.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic)!;
            var task=(Task)method.Invoke(null,args)!;await task;
            return task.GetType().GetProperty("Result")?.GetValue(task);
        }
        async Task<List<JsonElement>> Rows(string sql)
        {
            await using var q=new NpgsqlCommand(sql,c,tx);q.Parameters.AddWithValue("actor",actor);q.Parameters.AddWithValue("id",need);
            var rows=new List<JsonElement>();await using var r=await q.ExecuteReaderAsync();while(await r.ReadAsync())rows.Add(JsonSerializer.Deserialize<JsonElement>(r.GetString(0)));return rows;
        }
        async Task Probe(string name,Func<Task> test)
        {
            if(matchingOnly!=(name=="HAVEN matching"))return;
            await tx.SaveAsync("analytics_probe");
            try{await test();Console.WriteLine("PASS persisted analytical extraction "+name);}
            catch(Exception error){await tx.RollbackAsync("analytics_probe");Environment.ExitCode=1;var pg=error as PostgresException??error.InnerException as PostgresException;Console.WriteLine("FAIL "+name+": "+(pg is null?error.Message:pg.SqlState+" "+pg.MessageText));}
        }
        await Probe("HAVEN organization",async()=>{
            var source=typeof(AccountReadModels).Assembly.GetType("Conflumix.Api.HavenAnalyticsSource")!;
            var payload=await Invoke(source,"Read",c,tx,org,CancellationToken.None)??throw new Exception("Dataset bound exceeded");
            jobs.Add(("HAVEN organization","/v1/haven/organization-dashboard",payload));
        });
        await Probe("HAVEN matching",async()=>{
            var payload=await Invoke(typeof(HavenMatchingEndpoints),"Payload",c,tx,actor,"organization",null,CancellationToken.None,null)??throw new Exception("Organization not eligible");
            jobs.Add(("HAVEN matching","/v1/haven/matching-analysis",payload));
        });
        await Probe("HAVEN need receipts/progress",async()=>{
            var record=await Invoke(typeof(HavenNeedEndpoints),"Need",c,tx,need,org,false,CancellationToken.None)??throw new Exception("Existing owned need unavailable");
            var history=await Invoke(typeof(HavenNeedEndpoints),"History",c,tx,need,CancellationToken.None);
            var receipts=await Rows("SELECT evidence::text FROM app.haven_need_receipt_evidence(@id) evidence");
            jobs.Add(("HAVEN need progress","/v1/haven/need-progress",new{need=record,handovers=receipts,history,asOf=DateTimeOffset.UtcNow,evidenceKind="physical_receipts"}));
        });
        await Probe("FORGE marketplace/skills",async()=>{
            var tasks=await Rows(TaskAnalyticsEndpoints.MarketplaceRowsSql(new[]{"t.published_at IS NOT NULL","t.status IN ('published','receiving_proposals','under_review','solver_selected','in_progress','submitted','revision','completed','closed','expired')"}));
            var availability=await Rows(TaskAnalyticsEndpoints.SkillAvailabilitySql);
            jobs.Add(("FORGE marketplace","/forge/insights",new{tasks,availability}));
        });
        await Probe("FORGE proposals",async()=>{
            var proposals=await Rows(TaskAnalyticsEndpoints.ProposalRowsSql(false));
            jobs.Add(("FORGE proposals","/forge/proposal-summary",new{proposals,includeComparison=false}));
        });
        await tx.RollbackAsync();
        using var http=new HttpClient{Timeout=TimeSpan.FromSeconds(25)};
        foreach(var job in jobs)
        {
            using var response=await http.PostAsync("http://127.0.0.1:8000"+job.Path,new StringContent(JsonSerializer.Serialize(job.Payload,JsonSerializerOptions.Web),Encoding.UTF8,"application/json"));
            if(!response.IsSuccessStatusCode){Environment.ExitCode=1;Console.WriteLine("FAIL Python contract "+job.Name+" HTTP "+(int)response.StatusCode);continue;}
            using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            var body=json.RootElement;
            var state=body.TryGetProperty("state",out var value)?value.ToString():body.TryGetProperty("status",out value)?value.ToString():"structured response";
            if(job.Name=="HAVEN organization"&&body.GetProperty("activeNeedCount").GetInt32()<1)throw new Exception("Existing published need incorrectly reported as zero active needs");
            if(job.Name=="HAVEN need progress"&&(!body.TryGetProperty("receiptCount",out value)||value.ValueKind!=JsonValueKind.Number))throw new Exception("Receipt contract not loaded in live Python process");
            Console.WriteLine("PASS real DB to Python "+job.Name+" HTTP200; state="+state);
        }
        Console.WriteLine("Boundary: existing persisted authorized data under normal restricted database login; no authenticated browser/API session, business writes or fabricated source records.");
    }
}
