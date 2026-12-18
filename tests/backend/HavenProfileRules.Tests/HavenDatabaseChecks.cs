using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;

internal static class HavenDatabaseChecks
{
    public static async Task Run()
    {
        using var manifest=JsonDocument.Parse(File.ReadAllText(Environment.GetEnvironmentVariable("HAVEN_TEST_MANIFEST")??".tmp/haven-live-manifest.json"));
        var ids=manifest.RootElement.GetProperty("organizations").EnumerateArray().Select(x=>x.GetProperty("id").GetGuid()).ToArray();
        if(ids.Length!=2)throw new Exception("Two labelled fixtures required");
        var config=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").AddEnvironmentVariables().Build();
        await using var c=new NpgsqlConnection(config.GetConnectionString("Conflumix"));await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();
        await using var q=c.CreateCommand();q.Transaction=tx;
        q.CommandText="SELECT NOT rolsuper AND NOT rolbypassrls AND pg_has_role(current_user,'conflumix_app','MEMBER') FROM pg_roles WHERE rolname=current_user";
        if(await q.ExecuteScalarAsync() is not true)throw new Exception("Restricted runtime connection required");
        var owners=new List<Guid>();foreach(var id in ids){q.CommandText="SELECT created_by FROM app.organization WHERE id=@id AND (name LIKE 'HAVEN acceptance %' OR name LIKE 'HAVEN G2 acceptance %')";q.Parameters.Clear();q.Parameters.AddWithValue("id",id);owners.Add((Guid)(await q.ExecuteScalarAsync())!);}
        q.Parameters.Clear();q.CommandText=$"""
            DO $$ DECLARE n integer; BEGIN
              SELECT count(*) INTO n FROM app.haven_organization_profile; IF n<>0 THEN RAISE EXCEPTION 'Missing actor RLS failure'; END IF;
              PERFORM set_config('app.haven_actor','{owners[0]:D}',true);
              SELECT count(*) INTO n FROM app.haven_organization_profile; IF n<>1 THEN RAISE EXCEPTION 'Own visibility failure'; END IF;
              SELECT count(*) INTO n FROM app.haven_organization_profile WHERE organization_id='{ids[1]:D}'; IF n<>0 THEN RAISE EXCEPTION 'Foreign visibility failure'; END IF;
              BEGIN UPDATE app.haven_organization_profile SET owner_user_id='{owners[1]:D}' WHERE organization_id='{ids[0]:D}'; RAISE EXCEPTION 'Immutable owner update allowed'; EXCEPTION WHEN insufficient_privilege THEN NULL; END;
              BEGIN UPDATE app.haven_organization_profile SET data=data-'mission' WHERE organization_id='{ids[0]:D}'; RAISE EXCEPTION 'Invalid completion allowed'; EXCEPTION WHEN check_violation THEN NULL; END;
              BEGIN INSERT INTO app.haven_organization_profile SELECT * FROM app.haven_organization_profile WHERE organization_id='{ids[0]:D}'; RAISE EXCEPTION 'Duplicate profile allowed'; EXCEPTION WHEN unique_violation THEN NULL; END;
              PERFORM set_config('app.haven_actor','{owners[1]:D}',true);
              SELECT count(*) INTO n FROM app.haven_organization_document WHERE organization_id='{ids[0]:D}'; IF n<>0 THEN RAISE EXCEPTION 'Foreign documents visible'; END IF;
              BEGIN INSERT INTO app.haven_organization_document(organization_id,kind,object_path,name,mime_type,byte_size)
                VALUES('{ids[0]:D}','other',gen_random_uuid()::text||'/'||gen_random_uuid()::text,'RLS-only','image/png',1);
                RAISE EXCEPTION 'Foreign document insert allowed'; EXCEPTION WHEN insufficient_privilege THEN NULL; END;
            END $$;
            """;
        await q.ExecuteNonQueryAsync();await tx.RollbackAsync();
        Console.WriteLine("HAVEN actual restricted-login RLS/constraint checks: 8 passed, transaction rolled back. No role or grant change.");
    }
}
