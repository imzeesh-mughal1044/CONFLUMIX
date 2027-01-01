using Npgsql;
using NpgsqlTypes;

internal static class CanonicalAttribution
{
    // Execute the actual production INSERT, not a rewritten test imitation.
    internal static async Task Run(NpgsqlDataSource source)
    {
        var text=await File.ReadAllTextAsync("apps/api/MarketplaceIntelligenceEndpoints.cs");
        var begin=text.IndexOf("INSERT INTO app.marketplace_engagement_event",StringComparison.Ordinal);
        var end=text.IndexOf("ON CONFLICT DO NOTHING",begin,StringComparison.Ordinal)+"ON CONFLICT DO NOTHING".Length;
        var sql=text[begin..end];
        var checks=new List<string>();
        void Check(bool condition,string label){if(!condition)throw new Exception(label);checks.Add(label);}
        await using var connection=await source.OpenConnectionAsync();
        Guid product;
        await using(var read=new NpgsqlCommand("SELECT id FROM app.product_listing WHERE status='published' LIMIT 1",connection))product=(Guid)(await read.ExecuteScalarAsync())!;
        var visitor="a:"+Guid.NewGuid();var now=DateTimeOffset.UtcNow;var bucket=now.ToUnixTimeSeconds()/1800;
        await using(var tx=await connection.BeginTransactionAsync())
        {
            async Task<int> Insert(Guid id,string type,Guid? impression=null,long? customBucket=null,string? customVisitor=null)
            {
                await using var command=new NpgsqlCommand(sql,connection,tx);
                command.Parameters.AddWithValue("id",id);command.Parameters.AddWithValue("entity","product");
                command.Parameters.AddWithValue("listing",product);command.Parameters.AddWithValue("type",type);
                command.Parameters.AddWithValue("source","search");command.Parameters.AddWithValue("at",now);
                command.Parameters.AddWithValue("now",now);command.Parameters.AddWithValue("visitor",customVisitor??visitor);
                command.Parameters.AddWithValue("bucket",customBucket??(type=="impression"?bucket:now.ToUnixTimeSeconds()/5));
                command.Parameters.AddWithValue("impression_bucket",bucket);
                command.Parameters.Add("impression",NpgsqlDbType.Uuid).Value=(object?)impression??DBNull.Value;
                return await command.ExecuteNonQueryAsync();
            }
            var canonical=Guid.NewGuid();var alias=Guid.NewGuid();
            Check(await Insert(canonical,"impression")==1,"Canonical impression persisted");
            Check(await Insert(alias,"impression")==0,"Fresh-context impression deduplicated");
            var click=Guid.NewGuid();Check(await Insert(click,"listing_click",alias)==1,"Alias click inserted");
            await using(var read=new NpgsqlCommand("SELECT impression_id=@id FROM app.marketplace_engagement_event WHERE id=@click",connection,tx))
            {read.Parameters.AddWithValue("id",canonical);read.Parameters.AddWithValue("click",click);Check((bool)(await read.ExecuteScalarAsync())!,"Alias resolves same-visitor/entity/source/window canonical impression");}
            Check(await Insert(click,"listing_click",alias)==0,"Retry cannot duplicate canonical click");
            var later=Guid.NewGuid();Check(await Insert(later,"listing_click",alias,now.ToUnixTimeSeconds()/5+1)==1,"Later click retained without inflating linked count");
            await using(var read=new NpgsqlCommand("SELECT impression_id IS NULL FROM app.marketplace_engagement_event WHERE id=@click",connection,tx))
            {read.Parameters.AddWithValue("click",later);Check((bool)(await read.ExecuteScalarAsync())!,"Only first click linked to one impression");}
            var foreign=Guid.NewGuid();Check(await Insert(foreign,"listing_click",canonical,customVisitor:"a:"+Guid.NewGuid())==1,"Foreign visitor click remains independent");
            await using(var read=new NpgsqlCommand("SELECT impression_id IS NULL FROM app.marketplace_engagement_event WHERE id=@click",connection,tx))
            {read.Parameters.AddWithValue("click",foreign);Check((bool)(await read.ExecuteScalarAsync())!,"Foreign visitor cannot acquire another visitor association");}
            await tx.RollbackAsync();
        }
        await using(var read=new NpgsqlCommand("SELECT count(*) FROM app.marketplace_engagement_event WHERE visitor_key=@visitor",connection))
        {read.Parameters.AddWithValue("visitor",visitor);Check((long)(await read.ExecuteScalarAsync())! ==0,"Canonical fixture rows rolled back");}
        Directory.CreateDirectory(".tmp/trove-intelligence");
        await File.WriteAllTextAsync(".tmp/trove-intelligence/canonical-results.json",System.Text.Json.JsonSerializer.Serialize(new{checks=checks.Select(name=>new{name,pass=true}),fixtureRowsRemaining=0},new System.Text.Json.JsonSerializerOptions{WriteIndented=true}));
        Console.WriteLine($"PASS: {checks.Count} actual canonical-attribution SQL rollback checks.");
    }
}
