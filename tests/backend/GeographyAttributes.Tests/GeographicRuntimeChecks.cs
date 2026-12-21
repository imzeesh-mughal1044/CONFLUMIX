using Conflumix.Api;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class GeographicRuntimeChecks
{
    internal static async Task Run()
    {
        var passed=0;void Check(bool ok,string name){if(!ok)throw new InvalidOperationException(name);passed++;}
        var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();
        var secret=cfg.GetConnectionString("Conflumix");if(string.IsNullOrWhiteSpace(secret))throw new InvalidOperationException("Approved runtime configuration unavailable.");
        var options=DatabaseConnectionPolicy.Options(secret,1,true);
        Check(options.Username?.StartsWith("conflumix_api_login.",StringComparison.Ordinal)==true&&options.Username.EndsWith("ddjwwkhvtcmuwkjjukbk",StringComparison.Ordinal),"Restricted CONFLUMIX project login required");
        options.Timeout=Math.Min(options.Timeout,10);options.CommandTimeout=20;
        using var deadline=new CancellationTokenSource(TimeSpan.FromSeconds(60));var ct=deadline.Token;
        await using var connection=new NpgsqlConnection(options.ConnectionString);await connection.OpenAsync(ct);
        await using var tx=await connection.BeginTransactionAsync(System.Data.IsolationLevel.RepeatableRead,ct);
        await using(var ro=new NpgsqlCommand("SET TRANSACTION READ ONLY",connection,tx))await ro.ExecuteNonQueryAsync(ct);
        await using(var security=new NpgsqlCommand("""
            SELECT current_user='conflumix_api_login',NOT rolsuper AND NOT rolbypassrls,
              NOT has_table_privilege('anon','ref.geo_location','SELECT'),
              NOT has_table_privilege('authenticated','ref.geo_location','SELECT'),
              NOT has_table_privilege(current_user,'ref.geo_stage','SELECT'),
              NOT has_function_privilege(current_user,'ref.geo_publish(uuid)','EXECUTE')
            FROM pg_roles WHERE rolname=current_user
            """,connection,tx)){
            await using var reader=await security.ExecuteReaderAsync(ct);Check(await reader.ReadAsync(ct),"Runtime role inspected");
            for(var column=0;column<6;column++)Check(reader.GetBoolean(column),"Catalogue security guard "+column);
        }
        await using(var totals=new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM ref.geo_location WHERE status='active'),
              (SELECT count(*) FROM ref.geo_alias),
              (SELECT count(*) FROM ref.geo_source),
              (SELECT count(*) FROM ref.category_attribute_definition WHERE validation ? 'typed'),
              (SELECT count(*) FROM ref.geo_location g LEFT JOIN ref.geo_location parent ON parent.id=g.admin_parent_id
                WHERE g.admin_parent_id IS NOT NULL AND parent.id IS NULL)
            """,connection,tx)){
            await using var reader=await totals.ExecuteReaderAsync(ct);Check(await reader.ReadAsync(ct),"Current catalogue totals read in the restricted read-only transaction");
            Check(reader.GetInt64(0)==149680,"149680 active geographic records retained");
            Check(reader.GetInt64(1)==249693,"249693 source aliases retained");
            Check(reader.GetInt64(2)==149680,"Every imported geographic record retains provenance");
            Check(reader.GetInt64(3)==1488,"1488 typed definitions retained without duplicate seeding");
            Check(reader.GetInt64(4)==0,"No geographic parent orphan exists");
            Console.WriteLine($"Catalogue totals: locations={reader.GetInt64(0)}, aliases={reader.GetInt64(1)}, provenance={reader.GetInt64(2)}, typed={reader.GetInt64(3)}, orphans={reader.GetInt64(4)}.");
        }
        var locations=new Dictionary<string,Guid>();
        foreach(var name in new[]{"punjab province","lahore","karachi","pakistan"}){
            // Country source names need not literally equal the common alias Pakistan.
            await using var query=new NpgsqlCommand("SELECT id FROM ref.geo_location WHERE (@country OR normalized_name=@name) AND status='active' AND (@type::text IS NULL OR type=@type) ORDER BY population DESC NULLS LAST,id LIMIT 1",connection,tx);query.Parameters.AddWithValue("name",name);query.Parameters.AddWithValue("country",name=="pakistan");
            query.Parameters.AddWithValue("type",NpgsqlTypes.NpgsqlDbType.Text,(object?)(name=="pakistan"?"country":name=="punjab province"?"region":null)??DBNull.Value);
            var id=await query.ExecuteScalarAsync(ct);Check(id is Guid,"Published source place exists: "+name);locations[name]=(Guid)id!;
        }
        HavenMatchCandidate Candidate(string name)=>new(locations[name],null,"haven",Guid.Empty,"Controlled geographic reference","No business record is created",Guid.Empty,null,1,0,"not_applicable",[],LocationId:locations[name]);
        var candidates=new[]{Candidate("lahore"),Candidate("karachi"),Candidate("pakistan"),Candidate("lahore")};
        var scores=await GeographicMatching.Scores(connection,tx,locations["punjab province"],candidates,ct);
        Check(scores.Count==3,"Duplicate geographic candidates deduplicated");
        Check(scores[locations["lahore"]]==1,"Lahore is inside the Punjab scope");
        Check(scores[locations["karachi"]]==0,"Karachi is outside the Punjab scope");
        Check(scores[locations["pakistan"]] is null,"Country-only supply is not confirmed inside Punjab");
        Check((await GeographicMatching.Scores(connection,tx,null,candidates,ct)).Count==0,"Legacy-only requests retain their existing matching path");
        Check((await GeographicMatching.Scores(connection,tx,locations["punjab province"],[candidates[0] with{LocationId=null}],ct)).Count==0,"Unknown supply is not fabricated as zero-distance evidence");
        await using(var metadata=new NpgsqlCommand("SELECT count(*) FILTER(WHERE validation ? 'typed'),NOT has_table_privilege(current_user,'ref.category_attribute_definition','UPDATE'),has_column_privilege(current_user,'app.haven_organization_profile','location_id','UPDATE'),NOT has_table_privilege(current_user,'app.haven_organization_profile','UPDATE') FROM ref.category_attribute_definition",connection,tx)){
            await using var reader=await metadata.ExecuteReaderAsync(ct);Check(await reader.ReadAsync(ct)&&reader.GetInt64(0)>=1488,"Applied typed metadata is readable through the restricted runtime");
            Check(reader.GetBoolean(1),"Runtime cannot modify reference definitions");Check(reader.GetBoolean(2)&&reader.GetBoolean(3),"Geographic profile update remains column-scoped");
        }
        Guid laptop;
        await using(var q=new NpgsqlCommand("SELECT id FROM ref.category WHERE mode='trove' AND name='Laptops' AND parent_id IS NOT NULL AND is_active ORDER BY id LIMIT 1",connection,tx))laptop=(Guid)(await q.ExecuteScalarAsync(ct))!;
        var inheritance=typeof(TroveProductEndpoints).Assembly.GetType("Conflumix.Api.CategoryInheritance")!.GetProperty("EffectiveSql",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.GetValue(null)!.ToString()!;
        await using(var q=new NpgsqlCommand(inheritance,connection,tx)){
            q.Parameters.AddWithValue("category_id",laptop);q.Parameters.AddWithValue("seller_id",Guid.Empty);q.Parameters.AddWithValue("store_id",Guid.Empty);q.Parameters.AddWithValue("mode","trove");
            var rows=0;await using var r=await q.ExecuteReaderAsync(ct);while(await r.ReadAsync(ct)){rows++;Check(r.GetString(9)=="standard","No private custom definitions leak into a non-owner scope");}
            Check(rows>1,"Recursive standard-parent definition SQL executes against the real schema");
        }
        var numericSql=(string)typeof(SpecificationRange).GetMethod("Numeric",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static)!.Invoke(null,["specification.value","specification.rules"])!;
        foreach(var test in new[]{
            (Value:"{\"value\":16,\"unit\":\"GB\"}",Type:"measurement",Units:"[\"GB\",\"TB\",\"GiB\"]",QueryUnit:"GB",Expected:(decimal?)16000000000m),
            (Value:"{\"value\":1,\"unit\":\"TB\"}",Type:"measurement",Units:"[\"GB\",\"TB\"]",QueryUnit:"GB",Expected:(decimal?)1000000000000m),
            (Value:"{\"value\":1,\"unit\":\"GiB\"}",Type:"measurement",Units:"[\"GB\",\"GiB\"]",QueryUnit:"GB",Expected:(decimal?)1073741824m),
            (Value:"{\"value\":\"0.001\",\"unit\":\"kg\"}",Type:"measurement",Units:"[\"kg\",\"g\"]",QueryUnit:"g",Expected:(decimal?).001m),
            (Value:"{\"value\":8,\"unit\":\"Wh\"}",Type:"measurement",Units:"[\"Wh\"]",QueryUnit:"mAh",Expected:(decimal?)null),
            (Value:"\"8 GB\"",Type:"measurement",Units:"[\"GB\"]",QueryUnit:"GB",Expected:(decimal?)null),
            (Value:"{\"value\":\"NaN\",\"unit\":\"GB\"}",Type:"measurement",Units:"[\"GB\"]",QueryUnit:"GB",Expected:(decimal?)null),
            (Value:"{\"value\":8,\"unit\":\"TB\"}",Type:"measurement",Units:"[\"GB\"]",QueryUnit:"GB",Expected:(decimal?)null),
            (Value:"\"12.00000000000000000001\"",Type:"decimal",Units:"[]",QueryUnit:"",Expected:(decimal?)12.00000000000000000001m),
            (Value:"null",Type:"decimal",Units:"[]",QueryUnit:"",Expected:(decimal?)null),
            (Value:"\"1;SELECT 1\"",Type:"decimal",Units:"[]",QueryUnit:"",Expected:(decimal?)null)
        }){
            await using var query=new NpgsqlCommand($"SELECT ({numericSql}) IS NOT DISTINCT FROM @expected FROM (SELECT @value::jsonb AS value,@rules::jsonb AS rules) specification",connection,tx);
            var values=new Dictionary<string,Microsoft.Extensions.Primitives.StringValues>{{"specificationId",Guid.NewGuid().ToString()},{"specificationMin","0"}};if(test.QueryUnit!="")values["specificationUnit"]=test.QueryUnit;
            Check(SpecificationRange.Bind(new Microsoft.AspNetCore.Http.QueryCollection(values),query),"Range SQL parameters bind");
            query.Parameters.AddWithValue("value",test.Value);query.Parameters.AddWithValue("rules",$"{{\"version\":1,\"type\":\"{test.Type}\",\"units\":{test.Units}}}");query.Parameters.Add("expected",NpgsqlTypes.NpgsqlDbType.Numeric).Value=(object?)test.Expected??DBNull.Value;
            Check(await query.ExecuteScalarAsync(ct) is true,"Read-only PostgreSQL normalized numeric comparison: "+test.Type+"/"+test.QueryUnit);
        }
        await tx.RollbackAsync(ct);
        Console.WriteLine($"PASS {passed} actual restricted-login READ ONLY catalogue/security/geographic matching checks. No authenticated business mutation or database record created.");
    }
}
