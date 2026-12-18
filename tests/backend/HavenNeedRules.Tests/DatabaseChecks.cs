using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Npgsql;
internal static class DatabaseChecks {
 public static async Task Run(){
  using var manifest=JsonDocument.Parse(File.ReadAllText(".tmp/haven-g2-live.json"));var ids=manifest.RootElement.GetProperty("organizations").EnumerateArray().Select(x=>x.GetGuid()).ToArray();if(ids.Length!=2)throw new Exception("Two fixture organizations required");
  var cfg=new ConfigurationBuilder().AddUserSecrets("358379f0-303c-4c1f-93b2-43f9d9d8cb9e").Build();await using var c=new NpgsqlConnection(cfg.GetConnectionString("Conflumix"));await c.OpenAsync();await using var tx=await c.BeginTransactionAsync();await using var q=c.CreateCommand();q.Transaction=tx;
  q.CommandText="SELECT NOT rolsuper AND NOT rolbypassrls FROM pg_roles WHERE rolname=current_user";if(await q.ExecuteScalarAsync() is not true)throw new Exception("Restricted login required");
  var owners=new List<Guid>();foreach(var id in ids){q.Parameters.Clear();q.CommandText="SELECT created_by FROM app.organization WHERE id=@id AND name LIKE 'HAVEN G2 acceptance %'";q.Parameters.AddWithValue("id",id);if(await q.ExecuteScalarAsync() is not Guid owner)throw new Exception("Only labelled fixture organizations allowed");owners.Add(owner);}
  var need=Guid.NewGuid();var resource=Guid.NewGuid();var claim=Guid.NewGuid();
  q.Parameters.Clear();q.CommandText=$"""
   DO $$ DECLARE category uuid; locality uuid; n integer; completion timestamptz; BEGIN
    SELECT id INTO category FROM ref.category WHERE mode='haven' AND is_active ORDER BY name LIMIT 1;
    SELECT id INTO locality FROM ref.locality WHERE is_active ORDER BY id LIMIT 1;
    PERFORM set_config('app.haven_actor','{owners[0]}',true);
    INSERT INTO app.donation_need(id,requester_user_id,organization_id,client_request_id,category_id,title,description,intended_use,quantity_required,unit,status)
    VALUES('{need}','{owners[0]}','{ids[0]}','{need}',category,'ROLLBACK-ONLY G2 need','','',20,'items','draft');
    SELECT count(*) INTO n FROM app.donation_need WHERE id='{need}';IF n<>1 THEN RAISE EXCEPTION 'Own need missing';END IF;
    BEGIN UPDATE app.donation_need SET quantity_fulfilled=1 WHERE id='{need}';RAISE EXCEPTION 'Client receipt mutation allowed';EXCEPTION WHEN insufficient_privilege THEN NULL;END;
    BEGIN UPDATE app.donation_need SET quantity_required=0,version=2 WHERE id='{need}';RAISE EXCEPTION 'Invalid quantity allowed';EXCEPTION WHEN check_violation THEN NULL;END;
    BEGIN UPDATE app.donation_need SET status='fulfilled',version=2 WHERE id='{need}';RAISE EXCEPTION 'False fulfilment allowed';EXCEPTION WHEN check_violation THEN NULL;END;
    PERFORM set_config('app.haven_actor','{owners[1]}',true);
    SELECT count(*) INTO n FROM app.donation_need WHERE id='{need}';IF n<>0 THEN RAISE EXCEPTION 'Cross-owner RLS failure';END IF;
    BEGIN INSERT INTO app.haven_need_document(need_id,object_path,name,mime_type,byte_size) VALUES('{need}',gen_random_uuid()::text||'/'||gen_random_uuid()::text,'No object uploaded','image/png',1);RAISE EXCEPTION 'Foreign metadata insert allowed';EXCEPTION WHEN insufficient_privilege THEN NULL;END;
    PERFORM set_config('app.haven_actor','',true);PERFORM set_config('app.haven_public','on',true);
    SELECT count(*) INTO n FROM app.donation_need WHERE id='{need}';IF n<>0 THEN RAISE EXCEPTION 'Public draft leak';END IF;
    PERFORM set_config('app.haven_actor','{owners[0]}',true);
    UPDATE app.donation_need SET description='A rollback-only description for publication',intended_use='Controlled technical fixture only',cause='Education',resource_name='Desks',beneficiaries='Test groups',handover_requirement='Collect by arrangement',locality_id=locality,status='published',version=2 WHERE id='{need}';
    SELECT count(*) INTO n FROM app.haven_need_event WHERE need_id='{need}';IF n<>2 THEN RAISE EXCEPTION 'History count';END IF;
    SELECT completed_at INTO completion FROM app.haven_organization_profile WHERE organization_id='{ids[0]}';
    UPDATE app.haven_organization_profile SET completed_at=NULL WHERE organization_id='{ids[0]}';
    PERFORM set_config('app.haven_actor','',true);
    SELECT count(*) INTO n FROM app.donation_need WHERE id='{need}';IF n<>0 THEN RAISE EXCEPTION 'Incomplete profile public leak';END IF;
    SELECT count(*) INTO n FROM app.haven_organization_profile;IF n<>0 THEN RAISE EXCEPTION 'Public context exposed private profile';END IF;
    PERFORM set_config('app.haven_actor','{owners[0]}',true);
    UPDATE app.haven_organization_profile SET completed_at=completion WHERE organization_id='{ids[0]}';
    UPDATE app.organization SET verification_status='suspended' WHERE id='{ids[0]}';
    PERFORM set_config('app.haven_actor','',true);
    SELECT count(*) INTO n FROM app.donation_need WHERE id='{need}';IF n<>0 THEN RAISE EXCEPTION 'Suspended public leak';END IF;
    PERFORM set_config('app.haven_actor','{owners[0]}',true);
    UPDATE app.organization SET verification_status='unverified' WHERE id='{ids[0]}';
    INSERT INTO app.donation_resource(id,donor_user_id,category_id,title,slug,description,condition,total_quantity,available_quantity,unit,donor_type,status)
    VALUES('{resource}','{owners[0]}',category,'ROLLBACK-ONLY G2 supply','{resource}','Never committed','good_functional',20,20,'items','individual','active');
    INSERT INTO app.donation_claim(id,resource_id,claimant_user_id,requested_quantity,intended_use,status) VALUES('{claim}','{resource}','{owners[1]}',5,'ROLLBACK-ONLY','approved');
    INSERT INTO app.donation_allocation(resource_id,claim_id,need_id,quantity,status) VALUES('{resource}','{claim}','{need}',5,'reserved');
    BEGIN INSERT INTO app.donation_allocation(resource_id,claim_id,need_id,quantity,status) VALUES('{resource}','{claim}','{need}',16,'reserved');RAISE EXCEPTION 'Over-allocation allowed';EXCEPTION WHEN check_violation THEN NULL;END;
    BEGIN UPDATE app.donation_need SET quantity_required=21,version=3 WHERE id='{need}';RAISE EXCEPTION 'Allocated need rewrite allowed';EXCEPTION WHEN check_violation THEN NULL;END;
    BEGIN UPDATE app.donation_need SET status='closed',version=3 WHERE id='{need}';RAISE EXCEPTION 'Active allocation orphaned';EXCEPTION WHEN check_violation THEN NULL;END;
    UPDATE app.donation_resource SET unit='kg' WHERE id='{resource}';
    BEGIN INSERT INTO app.donation_allocation(resource_id,claim_id,need_id,quantity,status) VALUES('{resource}','{claim}','{need}',1,'reserved');RAISE EXCEPTION 'Unlike unit allocation allowed';EXCEPTION WHEN check_violation THEN NULL;END;
   END $$;
   """;
  await q.ExecuteNonQueryAsync();await tx.RollbackAsync();Console.WriteLine("HAVEN Group 2 restricted-login database: 15 ownership/history/quantity/partial-allocation/unit/conservation assertions passed; transaction rolled back.");
 }
}
