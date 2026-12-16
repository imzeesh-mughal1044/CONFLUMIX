#nullable enable
using System.Reflection;
using System.Net.Http.Json;
using System.Text.Json;
using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class ForgePublisherSkillsChecks
{
    public static async Task Run()
    {
        void Check(bool ok) { if (!ok) throw new Exception("Publisher required-skill regression"); }
        Check(ForgeTaskSkills.Normalize(" Data\t Craft ") == "data craft");
        Check(ForgeTaskSkills.Normalize("C#") != ForgeTaskSkills.Normalize("C++"));
        var config = new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var c = new NpgsqlConnection(config.GetConnectionString("Conflumix")); await c.OpenAsync();
        await using var tx = await c.BeginTransactionAsync(); await using var q = c.CreateCommand(); q.Transaction=tx;
        q.CommandText="SELECT id FROM app.app_user WHERE status='active' ORDER BY id LIMIT 2";
        var users=new List<Guid>(); await using(var r=await q.ExecuteReaderAsync())while(await r.ReadAsync())users.Add(r.GetGuid(0)); Check(users.Count==2);
        q.CommandText="SELECT id FROM ref.skill WHERE name='Web Development' AND is_active";var reference=(Guid)(await q.ExecuteScalarAsync())!;
        var input=new TaskWriteInput("Publisher skill rollback check","software-development",[reference.ToString()],"Isolated persisted skill verification; never committed.","Verified custom skills",["Relevant experience"],"Submit link","fixed",2000.25m,"PKR",DateTimeOffset.UtcNow.AddDays(10),"1–3 days","intermediate","remote","draft",null)
        {CustomSkills=[" Data   Craft ","C++","data CLEANING"]};
        Check(ForgeTaskSkills.Valid(input)); Check(!ForgeTaskSkills.Valid(input with {SkillIds=[],CustomSkills=[" "]}));
        Check(!ForgeTaskSkills.Valid(input with {CustomSkills=["Data Craft"," data  craft "]}));
        Check(!ForgeTaskSkills.Valid(input with {CustomSkills=[new string('x',101)]}));
        async Task<object?> Call(string method,params object?[] args){var t=(Task)typeof(TaskEndpoints).GetMethod(method,BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,args)!;await t;return t.GetType().GetProperty("Result")!.GetValue(t);}
        var ct=CancellationToken.None;var refs=await Call("ResolveReferences",c,tx,input,ct);
        var slug="publisher-skills-rollback-"+Guid.NewGuid().ToString("N");
        var draft=(TaskDto)(await Call("WriteTask",c,tx,null,users[0],slug,"draft",input,refs,ct))!;
        Check(draft.Skills.Count==2 && draft.CustomSkills.SequenceEqual(new[]{"C++","Data Craft"}));
        q.Parameters.AddWithValue("task",draft.Id);q.Parameters.AddWithValue("reference",reference);
        q.CommandText="SELECT count(*) FROM app.task_required_skill WHERE task_id=@task";Check((long)(await q.ExecuteScalarAsync())! == 4);
        q.CommandText="SELECT ("+ForgeTaskSkills.CoverageMatchSql+") FROM app.task t CROSS JOIN (SELECT ARRAY[@reference]::uuid[] skill_ids,ARRAY[' DATA  CRAFT ','c++','data craft',' WEB DEVELOPMENT ']::text[] custom_skills) f WHERE t.id=@task";
        Check((long)(await q.ExecuteScalarAsync())! == 3);
        var oldInput=input with {SkillIds=draft.Skills.Select(s=>s.Id.ToString()).ToArray(),CustomSkills=null};
        var oldRefs=await Call("ResolveReferences",c,tx,oldInput,ct);
        var published=(TaskDto)(await Call("WriteTask",c,tx,draft,users[0],slug,"published",oldInput,oldRefs,ct))!;
        Check(published.CustomSkills.Length==2 && published.Id==draft.Id);
        // Same extraction used by the live API, with nonzero custom demand.
        // Read within the rollback fixture, then send only that analytical payload to Python.
        q.Parameters.Clear(); q.Parameters.AddWithValue("task",draft.Id);
        q.CommandText=TaskAnalyticsEndpoints.MarketplaceRowsSql(["t.id=@task","t.published_at IS NOT NULL","t.status<>'draft'"]);
        var analyticalRows=new List<JsonElement>();
        await using(var reader=await q.ExecuteReaderAsync())while(await reader.ReadAsync())analyticalRows.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
        Check(analyticalRows.Count==1);
        var keys=analyticalRows[0].GetProperty("skillDeclarations").EnumerateArray().Select(x=>x.GetProperty("key").GetString()!).ToHashSet();
        Check(keys.Count==4 && keys.Contains("custom:data craft") && keys.Contains("custom:c++"));
        using(var http=new HttpClient{Timeout=TimeSpan.FromSeconds(30)}) {
            using var response=await http.PostAsJsonAsync((config["Analytics:BaseUrl"]??"http://127.0.0.1:8000")+"/forge/insights",new {tasks=analyticalRows,availability=Array.Empty<object>()});
            response.EnsureSuccessStatusCode();var result=await response.Content.ReadFromJsonAsync<JsonElement>();
            Check(result.GetProperty("cohortSize").GetInt32()==1);
            var demand=result.GetProperty("skills").EnumerateArray().ToDictionary(x=>x.GetProperty("key").GetString()!);
            Check(demand.Count==4 && keys.SetEquals(demand.Keys));
            Check(demand.Values.All(x=>x.GetProperty("value").GetInt32()==1 && x.GetProperty("percentage").GetDouble()==100));
            Check(result.GetProperty("skillHeatmap").GetProperty("columns").GetArrayLength()==4);
            var discoverySource=await File.ReadAllTextAsync("apps/api/TaskDiscoveryEndpoints.cs");
            var extraction=System.Text.RegularExpressions.Regex.Match(discoverySource,"""cmd.CommandText="(?<sql>SELECT jsonb_build_object\('id',t.id,'budget'[^\r\n]+?)"\+From""");
            Check(extraction.Success);
            q.CommandText=extraction.Groups["sql"].Value+SqlConstant("From")+" WHERE t.id=@task";
            var discoveryRows=new List<JsonElement>();
            await using(var reader=await q.ExecuteReaderAsync())while(await reader.ReadAsync())discoveryRows.Add(JsonSerializer.Deserialize<JsonElement>(reader.GetString(0)));
            Check(discoveryRows[0].GetProperty("skillDeclarations").GetArrayLength()==4);
            using var discoveryResponse=await http.PostAsJsonAsync((config["Analytics:BaseUrl"]??"http://127.0.0.1:8000")+"/forge/discovery-summary",new {tasks=discoveryRows});
            discoveryResponse.EnsureSuccessStatusCode();var discovery=await discoveryResponse.Content.ReadFromJsonAsync<JsonElement>();
            Check(discovery.GetProperty("skills").GetArrayLength()==4 && discovery.GetProperty("skills").EnumerateArray().All(x=>x.GetProperty("value").GetInt32()==1));
        }
        var read=(TaskDto)(await Call("ReadTask",c,tx,draft.Id,users[0],ct,false))!;Check(read.CustomSkills.Length==2);
        Check(await Call("ReadTask",c,tx,draft.Id,users[1],ct,false) is null);
        var edited=(TaskDto)(await Call("WriteTask",c,tx,read,users[0],slug,"published",oldInput with {CustomSkills=[]},oldRefs,ct))!;
        Check(edited.CustomSkills.Length==0 && edited.Skills.Count==2);
        var customOnly=input with {SkillIds=[],CustomSkills=["Unknown Tool"]};Check(ForgeTaskSkills.Valid(customOnly));
        var customRefs=await Call("ResolveReferences",c,tx,customOnly,ct);
        var final=(TaskDto)(await Call("WriteTask",c,tx,edited,users[0],slug,"published",customOnly,customRefs,ct))!;
        Check(final.Skills.Count==0 && final.CustomSkills.SequenceEqual(new[]{"Unknown Tool"}));
        var rows=await Call("ResolveReferences",c,tx,input with {CustomSkills=["WEB  DEVELOPMENT"]},ct);
        var error=rows!.GetType().GetField("Item3")!.GetValue(rows);Check(error is not null);
        q.Parameters.Clear(); q.Parameters.AddWithValue("auth", "");
        string SqlConstant(string name) => (string)typeof(TaskDiscoveryEndpoints).GetField(name,BindingFlags.NonPublic|BindingFlags.Static)!.GetRawConstantValue()!;
        q.CommandText="EXPLAIN SELECT "+SqlConstant("Projection")+SqlConstant("From")+" WHERE "+SqlConstant("PublicWhere");
        await using(var plan=await q.ExecuteReaderAsync())while(await plan.ReadAsync()){}
        var source=await File.ReadAllTextAsync("apps/api/ForgeProfileEndpoints.cs");
        var profileSql=System.Text.RegularExpressions.Regex.Match(source,"q.CommandText=\\$\\$\"\"\"(?<sql>[\\s\\S]*?)\"\"\";").Groups["sql"].Value;
        Check(profileSql.Length>0);q.Parameters.Clear();q.Parameters.AddWithValue("proposal",Guid.Empty);q.Parameters.AddWithValue("viewer",users[0]);
        q.CommandText="EXPLAIN "+profileSql.Replace("{{ForgeTaskSkills.CoverageMatchSql}}",ForgeTaskSkills.CoverageMatchSql);
        await using(var plan=await q.ExecuteReaderAsync())while(await plan.ReadAsync()){}
        await tx.RollbackAsync();await using var post=c.CreateCommand();post.CommandText="SELECT count(*) FROM app.task WHERE id=@id";post.Parameters.AddWithValue("id",draft.Id);Check((long)(await post.ExecuteScalarAsync())! == 0);
        Console.WriteLine("PASS: required-skill normalization/limits, real resolver/reference-name canonicalization, custom-only and mixed persistence, draft/publish/edit/omission/removal, owner isolation, 3-of-4 coverage and rollback cleanup. No Solver profile/reference writes; not authenticated HTTP acceptance.");
        Console.WriteLine("PASS: duplicate Solver reference/custom declarations do not inflate coverage; production API SQL and live Python return the same four skill keys, including two custom requirements, each counted once at 100% in a one-task cohort.");
    }
}
