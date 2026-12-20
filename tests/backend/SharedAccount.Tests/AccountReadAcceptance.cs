using Conflumix.Api;
using Npgsql;
using System.Text.Json;
using System.Data;
using System.Reflection;
using System.Text;

internal static class AccountReadAcceptance
{
    internal static async Task Run()
    {
        var configPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Microsoft","UserSecrets","358379f0-303c-4c1f-93b2-43f9d9d8cb9e","secrets.json");
        using var config=JsonDocument.Parse(await File.ReadAllTextAsync(configPath));
        await using var c=new NpgsqlConnection(config.RootElement.GetProperty("ConnectionStrings:Conflumix").GetString());await c.OpenAsync();
        await using var tx=await c.BeginTransactionAsync(IsolationLevel.RepeatableRead);
        await using(var q=new NpgsqlCommand("SET TRANSACTION READ ONLY; SELECT set_config('app.haven_public','on',true)",c,tx))await q.ExecuteNonQueryAsync();
        Guid actor;
        await using(var q=new NpgsqlCommand("SELECT requester_user_id FROM app.donation_need WHERE id='6af9ff68-1c1d-446c-adfd-f617d98b70fc'::uuid",c,tx))actor=(Guid)(await q.ExecuteScalarAsync())!;
        await using(var q=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true),set_config('app.lifecycle_actor',@actor,true),set_config('app.haven_public','off',true)",c,tx)){q.Parameters.AddWithValue("actor",actor.ToString());await q.ExecuteNonQueryAsync();}
        var read=typeof(AccountHistoryEndpoints).GetMethod("ReadJson",BindingFlags.Static|BindingFlags.NonPublic)!;
        async Task<string> Query(string name,string sql,AccountHistoryEndpoints.Filters f)
        {
            await tx.SaveAsync("probe");
            try
            {
                var json=await (Task<string?>)read.Invoke(null,new object[]{c,tx,sql,actor,f,CancellationToken.None})!;
                using var parsed=JsonDocument.Parse(json!);
                var detail=parsed.RootElement.TryGetProperty("total",out var total)?" total="+total.GetInt32():"";
                Console.WriteLine("PASS persisted read "+name+detail);
                return json!;
            }
            catch(Exception e)
            {
                await tx.RollbackAsync("probe");
                var pg=e as PostgresException??e.InnerException as PostgresException;
                Environment.ExitCode=1; Console.WriteLine("FAIL persisted read "+name+": "+(pg is null?e.GetType().Name:pg.SqlState+" "+pg.MessageText));
                return "";
            }
        }
        var filters=new AccountHistoryEndpoints.Filters(1,20,"","","","",null,null,"received");
        await Query("summary",AccountHistoryEndpoints.SummarySql,filters);
        var analytics=await Query("analytics",AccountHistoryEndpoints.AnalyticsSql,filters);
        await Query("activity",AccountHistoryEndpoints.HistorySql(AccountReadModels.Activity+AccountHistoryEndpoints.TransitionActivity,""),filters);
        var transactionSource=(string)typeof(AccountHistoryEndpoints).GetField("TransactionSource",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        await Query("transactions",AccountHistoryEndpoints.HistorySql(transactionSource,"AND (@direction='' OR direction=@direction)"),filters);
        var acquisitions=(string)typeof(OwnedItemEndpoints).GetField("Acquisitions",BindingFlags.Static|BindingFlags.NonPublic)!.GetRawConstantValue()!;
        await Query("owned-acquisitions","WITH acquired AS ("+acquisitions+") SELECT jsonb_build_object('items',coalesce((SELECT jsonb_agg(a) FROM acquired a),'[]'::jsonb))::text",filters);
        foreach(var mode in new[]{"","trove","reuse","forge","haven"})
        {
            await Query("exchange/"+(mode==""?"all":mode),AccountHistoryEndpoints.HistorySql(AccountReadModels.Activity+AccountHistoryEndpoints.TransitionActivity,"AND mode IN ('trove','reuse','forge','haven')"),filters with{Mode=mode});
            await Query("exchange/date/"+(mode==""?"all":mode),AccountHistoryEndpoints.HistorySql(AccountReadModels.Activity+AccountHistoryEndpoints.TransitionActivity,"AND mode IN ('trove','reuse','forge','haven')"),filters with{Mode=mode,From=new DateTime(2026,12,1,0,0,0,DateTimeKind.Utc),Until=new DateTime(2027,1,1,0,0,0,DateTimeKind.Utc)});
        }
        foreach(var tab in new[]{"received","submitted","pending"})
            await Query("reviews/"+tab,AccountHistoryEndpoints.HistorySql("SELECT r.*,'review'::text AS kind FROM ("+(tab=="pending"?AccountReviewReadModels.Pending:AccountReviewReadModels.Reviews)+") r","AND direction=@tab"),filters with{Tab=tab});
        await tx.RollbackAsync();
        if(analytics.Length>0)
        {
            using var http=new HttpClient{Timeout=TimeSpan.FromSeconds(20)};
            using var response=await http.PostAsync("http://localhost:8000/v1/account/analysis",new StringContent(analytics,Encoding.UTF8,"application/json"));
            Console.WriteLine("Python account analysis HTTP "+(int)response.StatusCode);
            if(!response.IsSuccessStatusCode)throw new Exception("Python rejected persisted analytics payload");
            using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Console.WriteLine("Persisted analytics state="+json.RootElement.GetProperty("state").GetString()+"; activity groups="+json.RootElement.GetProperty("activity").GetArrayLength()+"; payment months="+json.RootElement.GetProperty("months").GetArrayLength());
        }
        Console.WriteLine("Boundary: normal restricted DB login, real account selected by existing need; no authenticated HTTP session or records changed.");
    }
}
