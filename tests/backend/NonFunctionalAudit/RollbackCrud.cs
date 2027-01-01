using System.Diagnostics;
using System.Text.Json;
using Npgsql;

internal static class RollbackCrud
{
    public static async Task Run(NpgsqlConnection connection,string output)
    {
        await using(var triggers=new NpgsqlCommand("SELECT pg_get_functiondef(t.tgfoid) FROM pg_trigger t JOIN pg_class c ON c.oid=t.tgrelid JOIN pg_namespace n ON n.oid=c.relnamespace WHERE n.nspname='app' AND c.relname IN ('product_listing','reuse_listing','task','donation_resource') AND NOT t.tgisinternal",connection)) {
            await using var reader=await triggers.ExecuteReaderAsync();
            while(await reader.ReadAsync())if(System.Text.RegularExpressions.Regex.IsMatch(reader.GetString(0),@"net\.http|http_post|dblink|lo_import|pg_write|COPY\s+.*PROGRAM",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                throw new InvalidOperationException("Review potentially external trigger effects before rollback fixtures");
        }
        // Existing actors only. Every business write targets one new UUID in a
        // transaction that is ALWAYS rolled back; never creates an Auth/app user.
        var cases=new[]{
            (Mode:"TROVE",Table:"product_listing",Owner:"seller_profile_id",Actor:"SELECT seller_profile_id FROM app.store WHERE mode='trove' AND status='active' ORDER BY id LIMIT 1",Create:"""
                INSERT INTO app.product_listing(id,store_id,seller_profile_id,category_id,title,slug,description,price,stock_quantity,attributes,delivery_terms,cancellation_terms,return_terms)
                SELECT @id,s.id,s.seller_profile_id,(SELECT id FROM ref.category WHERE mode='trove' AND is_active ORDER BY id LIMIT 1),@title,@slug,'Isolated rollback fixture',1,0,'{}','Collection','Before fulfillment','By arrangement'
                FROM app.store s WHERE s.mode='trove' AND s.status='active' AND s.seller_profile_id=@actor ORDER BY s.id LIMIT 1 RETURNING id
                """,Delete:"DELETE FROM app.product_listing WHERE id=@id AND seller_profile_id=@actor AND status='draft'"),
            (Mode:"RELAY",Table:"reuse_listing",Owner:"owner_user_id",Actor:"SELECT owner_user_id FROM app.reuse_listing WHERE owner_user_id IS NOT NULL ORDER BY id LIMIT 1",Create:"""
                INSERT INTO app.reuse_listing(id,owner_user_id,category_id,title,slug,description,asking_price,condition,classification,seller_type,quantity)
                VALUES(@id,@actor,(SELECT id FROM ref.category WHERE mode='reuse' AND is_active ORDER BY id LIMIT 1),@title,@slug,'Isolated rollback fixture',1,'good','pre_owned','individual',1) RETURNING id
                """,Delete:"UPDATE app.reuse_listing SET status='removed',version=version+1 WHERE id=@id AND owner_user_id=@actor AND status='draft'"),
            (Mode:"FORGE",Table:"task",Owner:"owner_user_id",Actor:"SELECT owner_user_id FROM app.task ORDER BY id LIMIT 1",Create:"""
                INSERT INTO app.task(id,owner_user_id,category_id,title,slug,description,expected_outcome,expected_deliverable,budget_type,budget_amount,currency,deadline,arrangement,status,pricing_contract_version)
                VALUES(@id,@actor,(SELECT id FROM ref.category WHERE mode='forge' AND is_active ORDER BY id LIMIT 1),@title,@slug,'Isolated rollback fixture','Fixture output','Fixture output','fixed',1,'PKR',now()+interval '7 days','remote','draft',1) RETURNING id
                """,Delete:"UPDATE app.task SET status='cancelled',version=version+1 WHERE id=@id AND owner_user_id=@actor AND status='draft'"),
            (Mode:"HAVEN",Table:"donation_resource",Owner:"donor_user_id",Actor:"SELECT donor_user_id FROM app.donation_resource ORDER BY id LIMIT 1",Create:"""
                INSERT INTO app.donation_resource(id,donor_user_id,category_id,title,slug,description,condition,total_quantity,available_quantity,unit,donor_type,handover_method,status,client_request_id)
                VALUES(@id,@actor,(SELECT id FROM ref.category WHERE mode='haven' AND is_active ORDER BY id LIMIT 1),@title,@slug,'Isolated rollback fixture','good_functional',1,1,'items','individual','Collection by arrangement','draft',@id) RETURNING id
                """,Delete:"UPDATE app.donation_resource SET status='archived',version=version+1 WHERE id=@id AND donor_user_id=@actor AND status='draft'")
        };
        var results=new List<object>();var failed=false;
        foreach(var test in cases) {
            var id=Guid.NewGuid();var samples=new List<object>();string status="verified",stage="setup";string? sqlState=null;
            await using(var tx=await connection.BeginTransactionAsync()) {
                try {
                    await using(var safety=new NpgsqlCommand("SET LOCAL statement_timeout='3s'; SET LOCAL lock_timeout='500ms'",connection,tx))await safety.ExecuteNonQueryAsync();
                    await using var identity=new NpgsqlCommand(test.Actor,connection,tx);
                    if(await identity.ExecuteScalarAsync() is not Guid actor)throw new InvalidOperationException("No existing actor available");
                    if(test.Mode=="HAVEN") {await using var context=new NpgsqlCommand("SELECT set_config('app.haven_actor',@actor,true)",connection,tx);context.Parameters.AddWithValue("actor",actor.ToString("D"));await context.ExecuteScalarAsync();}
                    async Task<object?> Execute(string operation,string sql,Guid? owner=null) {
                        stage=operation;var watch=Stopwatch.StartNew();await using var command=new NpgsqlCommand(sql,connection,tx);
                        command.Parameters.AddWithValue("id",id);command.Parameters.AddWithValue("actor",owner??actor);
                        if(operation=="create"){command.Parameters.AddWithValue("title","Rollback-only non-functional fixture");command.Parameters.AddWithValue("slug","rollback-"+id.ToString("N"));}
                        var value=await command.ExecuteScalarAsync();samples.Add(new{operation,elapsedMs=watch.Elapsed.TotalMilliseconds});return value;
                    }
                    if(await Execute("create",test.Create) is not Guid created||created!=id)throw new InvalidOperationException("Fixture creation unavailable");
                    if(await Execute("read",$"SELECT version FROM app.{test.Table} WHERE id=@id AND {test.Owner}=@actor") is not int version)throw new InvalidOperationException("Fixture read failed");
                    if(await Execute("update",$"UPDATE app.{test.Table} SET title='Updated rollback-only fixture',version=version+1 WHERE id=@id AND {test.Owner}=@actor AND version={version} RETURNING version") is not int changed||changed!=version+1)throw new InvalidOperationException("Versioned fixture update failed");
                    if(await Execute("stale_version",$"UPDATE app.{test.Table} SET title='Must not apply' WHERE id=@id AND {test.Owner}=@actor AND version={version} RETURNING id") is not null)throw new InvalidOperationException("Stale version accepted");
                    if(await Execute("foreign_owner",$"UPDATE app.{test.Table} SET title='Must not apply' WHERE id=@id AND {test.Owner}=@actor RETURNING id",Guid.NewGuid()) is not null)throw new InvalidOperationException("Foreign owner predicate failed");
                    if(await Execute("delete_or_withdraw",test.Delete+" RETURNING id") is not Guid deleted||deleted!=id)throw new InvalidOperationException("Fixture removal unavailable");
                }catch(PostgresException error){status="failed";sqlState=error.SqlState;}
                catch(InvalidOperationException){status="failed";}
                finally{await tx.RollbackAsync();}
            }
            await using var clean=new NpgsqlCommand($"SELECT NOT EXISTS(SELECT 1 FROM app.{test.Table} WHERE id=@id)",connection);clean.Parameters.AddWithValue("id",id);
            var rolledBack=await clean.ExecuteScalarAsync() is true;
            results.Add(new{test.Mode,status,stage,sqlState,rolledBack,samples});
            failed|=status!="verified";
            if(!rolledBack)throw new InvalidOperationException("Rollback verification failed; stop all test writes");
            Console.WriteLine($"{test.Mode}: {status}; rollback verified={rolledBack}");
        }
        await File.WriteAllTextAsync(output,JsonSerializer.Serialize(new{utc=DateTimeOffset.UtcNow,
            scope="Restricted-role SQL CRUD on new unpublished rollback-only UUIDs and existing actors. Logical removal retained where appropriate. Not HTTP/domain lifecycle acceptance. No accounts, payments, genuine rows or migrations changed.",results},new JsonSerializerOptions{WriteIndented=true}));
        if(failed)throw new InvalidOperationException("One or more rollback CRUD fixtures failed; inspect redacted results");
    }
}
