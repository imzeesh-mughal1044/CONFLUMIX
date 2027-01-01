using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

internal static class BrowserAcceptance
{
    public static async Task Verify(NpgsqlDataSource data)
    {
        using var source = JsonDocument.Parse(await File.ReadAllTextAsync(".tmp/intelligence-persistence/browser.private.json"));
        var root = source.RootElement;
        await using var connection = await data.OpenConnectionAsync();
        var accounts = new Dictionary<string, Guid>();
        foreach (var token in root.GetProperty("tokens").EnumerateObject())
        {
            var payload = token.Value.GetString()!.Split('.')[1].Replace('-','+').Replace('_','/');
            payload = payload.PadRight((payload.Length+3)/4*4,'=');
            using var jwt = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromBase64String(payload)));
            await using var account = new NpgsqlCommand("select id from app.app_user where auth_user_id=@id",connection);
            account.Parameters.AddWithValue("id",Guid.Parse(jwt.RootElement.GetProperty("sub").GetString()!));
            accounts[token.Name]=(Guid)(await account.ExecuteScalarAsync())!;
        }
        var checks = new List<object>(); var failures=0;
        void Check(string name,bool passed,object? detail=null){checks.Add(new{name,passed,detail});if(!passed)failures++;}
        foreach(var surface in root.GetProperty("entities").EnumerateArray())
        {
            var identity=surface.GetProperty("identity").GetString()!;
            var kind=surface.GetProperty("type").GetString()!;
            var id=surface.GetProperty("id").GetGuid();
            Guid? actor=accounts.TryGetValue(identity,out var a)?a:null;
            await using var tx=await connection.BeginTransactionAsync();
            await using(var context=new NpgsqlCommand("select set_config('app.haven_actor',@actor,true),set_config('app.haven_public','on',true)",connection,tx)){
                context.Parameters.AddWithValue("actor",actor?.ToString()??"");await context.ExecuteNonQueryAsync();
            }
            var ownerSql=kind switch{
                "product"=>"select exists(select 1 from app.product_listing p join app.seller_profile s on s.id=p.seller_profile_id where p.id=@id and s.user_id=@actor)",
                "reuse_listing"=>"select exists(select 1 from app.reuse_listing l left join app.seller_profile s on s.id=l.seller_profile_id where l.id=@id and coalesce(l.owner_user_id,s.user_id)=@actor)",
                "task"=>"select exists(select 1 from app.task where id=@id and owner_user_id=@actor)",
                "need"=>"select exists(select 1 from app.donation_need n join app.organization_member m on m.organization_id=n.organization_id where n.id=@id and m.user_id=@actor and m.role='owner' and m.status='active')",
                "resource"=>"select exists(select 1 from app.donation_resource where id=@id and donor_user_id=@actor)",
                _=>throw new InvalidOperationException("Unknown browser entity")};
            await using var owner=new NpgsqlCommand(ownerSql,connection,tx);
            owner.Parameters.AddWithValue("id",id);owner.Parameters.AddWithValue("actor",NpgsqlDbType.Uuid).Value=actor is Guid v?v:DBNull.Value;
            var owned=(bool)(await owner.ExecuteScalarAsync())!;
            var ids=new List<Guid>();var expected=new Dictionary<Guid,string>();var windows=new HashSet<string>();
            foreach(var batch in root.GetProperty("batches").EnumerateArray().Where(b=>b.GetProperty("identity").GetString()==identity))
            foreach(var e in batch.GetProperty("body").GetProperty("events").EnumerateArray().Where(e=>e.GetProperty("entityId").GetGuid()==id)){
                var eventId=e.GetProperty("id").GetGuid();ids.Add(eventId);
                expected[eventId]=actor is Guid accountId?"u:"+accountId:"a:"+batch.GetProperty("body").GetProperty("browserId").GetString();
                var type=e.GetProperty("type").GetString()!;var seconds=type is "listing_click" or "contact_initiation"?5:1800;
                var bucket=e.GetProperty("occurredAt").GetDateTimeOffset().ToUnixTimeSeconds()/seconds;
                windows.Add(type+":"+e.GetProperty("source").GetString()+":"+bucket);
            }
            // A previous genuine run/context can already own the same authenticated
            // bucket. Its original ID must remain authoritative, rather than require
            // another row for the newly captured browser ID (which would defeat dedup).
            await using var query=new NpgsqlCommand("""
                select id,event_type,visitor_key from app.marketplace_engagement_event
                where id=any(@ids) or (entity_type=@kind and entity_id=@entity and visitor_key=any(@visitors)
                  and event_type||':'||source||':'||window_bucket::text=any(@windows))
                """,connection,tx);
            query.Parameters.AddWithValue("ids",ids.ToArray());
            query.Parameters.AddWithValue("kind",kind);query.Parameters.AddWithValue("entity",id);
            query.Parameters.AddWithValue("visitors",expected.Values.Distinct().ToArray());query.Parameters.AddWithValue("windows",windows.ToArray());
            var types=new HashSet<string>();var count=0;var matches=true;
            await using(var reader=await query.ExecuteReaderAsync())while(await reader.ReadAsync()){
                count++;types.Add(reader.GetString(1));matches &= expected.Values.Contains(reader.GetString(2));
            }
            var label=identity+" "+surface.GetProperty("name").GetString();
            Check(label+" authoritative persisted identity",matches);
            Check(label+(owned?" owner self-visits excluded":" browser impression/click/detail persisted"),owned?count==0:new[]{"impression","listing_click","detail_view"}.All(types.Contains),new{owned,count,types});
            await tx.RollbackAsync();
        }
        var result=new{checks,failures};
        await File.WriteAllTextAsync(".tmp/intelligence-persistence/database-browser-results.json",JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"Actual browser database verification: {checks.Count-failures}/{checks.Count} passed.");
        if(failures>0)throw new Exception("Browser persistence/identity acceptance failed; see sanitized evidence.");
    }
}
