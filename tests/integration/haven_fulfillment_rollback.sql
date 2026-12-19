-- Execute after review migration inside a transaction that MUST be rolled back.
-- Clone synthetic test rows only. Existing six needs/resources are read-only templates.
DO $$
DECLARE template app.donation_need%ROWTYPE;resource_template app.donation_resource%ROWTYPE;
 donor uuid;recipient uuid;resource uuid;need uuid;claim uuid;allocation uuid;handover uuid;receipt uuid;version integer;scenario integer;answer jsonb;before_notices bigint;
BEGIN
 SELECT * INTO template FROM app.donation_need WHERE status='published' AND app.haven_public_organization_eligible(organization_id) ORDER BY id LIMIT 1;
 SELECT * INTO resource_template FROM app.donation_resource WHERE status='active' ORDER BY id LIMIT 1;
 IF template.id IS NULL OR resource_template.id IS NULL THEN RAISE EXCEPTION 'Eligible persisted need and resource templates required'; END IF;
 recipient=template.requester_user_id;
 SELECT id INTO donor FROM app.app_user WHERE status='active' AND id<>recipient ORDER BY id LIMIT 1;
 FOR scenario IN 1..3 LOOP
  resource=gen_random_uuid();need=gen_random_uuid();claim=gen_random_uuid();receipt=gen_random_uuid();
  PERFORM set_config('app.haven_actor',recipient::text,true);
  INSERT INTO app.donation_need SELECT (jsonb_populate_record(NULL::app.donation_need,to_jsonb(template)||jsonb_build_object('id',need,'client_request_id',gen_random_uuid(),'title','Rollback-only fulfillment need','version',1,'quantity_required',CASE WHEN scenario=3 THEN 12 ELSE 20 END,'quantity_fulfilled',0,'approved_by',NULL,'approved_at',NULL,'status','published','needed_by',NULL,'created_at',now(),'updated_at',now()))).*;
  PERFORM set_config('app.haven_actor',donor::text,true);
  INSERT INTO app.donation_resource SELECT (jsonb_populate_record(NULL::app.donation_resource,to_jsonb(resource_template)||jsonb_build_object('id',resource,'slug',resource::text,'title','Rollback-only fulfillment resource','donor_user_id',donor,'donor_type','individual','donor_organization_id',NULL,'item_id',NULL,'client_request_id',gen_random_uuid(),'version',1,'total_quantity',20,'available_quantity',20,'category_id',template.category_id,'unit',template.unit,'status','active','availability','available','created_at',now(),'updated_at',now()))).*;
  INSERT INTO app.donation_claim(id,resource_id,claimant_user_id,organization_id,requested_quantity,intended_use,direction,need_id,source_mode,source_owner_user_id,created_by_user_id,category_id,unit,client_request_id,consent_digest,consent_snapshot,source_snapshot)
  VALUES(claim,resource,recipient,template.organization_id,12,'Rollback-only exact quantity fulfillment validation','donor_offer',need,'haven',donor,donor,template.category_id,template.unit,gen_random_uuid(),repeat('a',64),'{}','{}');
  PERFORM set_config('app.haven_actor',recipient::text,true);
  UPDATE app.donation_claim SET status='approved',approved_quantity=12,review_outcome='approved',decided_by=recipient,decided_at=now(),version=2 WHERE id=claim;
  INSERT INTO app.donation_allocation(claim_id,need_id,quantity,allocated_by) VALUES(claim,need,12,recipient) RETURNING id INTO allocation;
  IF (SELECT available_quantity FROM app.donation_resource WHERE id=resource)<>8 THEN RAISE EXCEPTION 'Allocation stock reservation failed'; END IF;
  BEGIN PERFORM app.haven_handover_action('trove',allocation,'start','{}');RAISE EXCEPTION 'Wrong marketplace accepted';EXCEPTION WHEN insufficient_privilege THEN NULL;END;
  answer=app.haven_handover_action('organization',allocation,'start','{}');handover=(answer->>'id')::uuid;
  answer=app.haven_handover_action('organization',allocation,'start','{}');
  IF (answer->>'id')::uuid<>handover OR NOT(answer->>'replayed')::boolean THEN RAISE EXCEPTION 'Start retry is not idempotent';END IF;
  answer=app.haven_handover_action('organization',handover,'propose',jsonb_build_object('version',1,'method','organization_collection','scheduledAt',now()+interval '2 days','location','Synthetic private location','contact','Synthetic private contact'));
  BEGIN PERFORM app.haven_handover_action('organization',handover,'confirm','{"version":2}');RAISE EXCEPTION 'Proposer confirmed own arrangement';EXCEPTION WHEN check_violation THEN NULL;END;
  PERFORM set_config('app.haven_actor',donor::text,true);
  PERFORM app.haven_handover_action('donor',handover,'confirm','{"version":2}');
  PERFORM app.haven_handover_action('donor',handover,'propose',jsonb_build_object('version',3,'method','contributor_dropoff','scheduledAt',now()+interval '3 days','location','Rescheduled private location','contact','Synthetic private contact'));
  PERFORM set_config('app.haven_actor',recipient::text,true);
  PERFORM app.haven_handover_action('organization',handover,'confirm','{"version":4}');
  PERFORM set_config('app.haven_actor',donor::text,true);
  PERFORM app.haven_handover_action('donor',handover,'ready','{"version":5}');
  PERFORM app.haven_handover_action('donor',handover,'dispatch','{"version":6,"notes":"Synthetic manually reported transfer"}');
  IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 THEN RAISE EXCEPTION 'Dispatch became receipt';END IF;
  BEGIN PERFORM app.haven_handover_action('donor',handover,'receive',jsonb_build_object('version',7,'quantity',8,'requestId',receipt,'confirmed',true));RAISE EXCEPTION 'Donor confirmed recipient receipt';EXCEPTION WHEN insufficient_privilege THEN NULL;END;
  PERFORM set_config('app.haven_actor',recipient::text,true);
  BEGIN PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',7,'quantity',13,'requestId',receipt,'confirmed',true));RAISE EXCEPTION 'Excess receipt accepted';EXCEPTION WHEN check_violation THEN NULL;END;
  PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',7,'quantity',8,'requestId',receipt,'confirmed',true));
  SELECT count(*) INTO before_notices FROM app.notification WHERE entity_id=handover;
  answer=app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',7,'quantity',8,'requestId',receipt,'confirmed',true));
  IF NOT(answer->>'replayed')::boolean OR (SELECT count(*) FROM app.notification WHERE entity_id=handover)<>before_notices THEN RAISE EXCEPTION 'Duplicate receipt or notification'; END IF;
  IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>8 OR app.haven_reserved_need_quantity(need)<>4 OR (SELECT available_quantity FROM app.donation_resource WHERE id=resource)<>8 THEN RAISE EXCEPTION 'Partial receipt double-counted allocation or stock';END IF;
  IF (SELECT quantity_required FROM app.donation_need WHERE id=need)-(SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)-app.haven_reserved_need_quantity(need)<>(CASE WHEN scenario=3 THEN 0 ELSE 8 END) THEN RAISE EXCEPTION 'Remaining unallocated amount incorrect';END IF;
  BEGIN PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',8,'quantity',1,'requestId',receipt,'confirmed',true));RAISE EXCEPTION 'Different receipt reused key';EXCEPTION WHEN check_violation THEN NULL;END;
  IF scenario=1 THEN
   PERFORM app.haven_handover_action('organization',handover,'issue','{"version":8,"notes":"Synthetic damaged outstanding units"}');
   PERFORM app.haven_handover_action('organization',handover,'cancel','{"version":9,"notes":"Return only unreceived held quantity"}');
   BEGIN UPDATE app.donation_need d SET unit='incompatible-unit',version=d.version+1 WHERE d.id=need;RAISE EXCEPTION 'Cancelled remainder allowed received unit rewrite';EXCEPTION WHEN check_violation THEN NULL;END;
   BEGIN UPDATE app.donation_need d SET quantity_required=25,version=d.version+1 WHERE d.id=need;RAISE EXCEPTION 'Cancelled remainder allowed received quantity meaning rewrite';EXCEPTION WHEN check_violation THEN NULL;END;
   IF (SELECT available_quantity FROM app.donation_resource WHERE id=resource)<>12 OR (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>8 OR app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'Partial cancellation restored received stock or retained hold';END IF;
  ELSE
   PERFORM app.haven_handover_action('organization',handover,'receive',jsonb_build_object('version',8,'quantity',4,'requestId',gen_random_uuid(),'confirmed',true));
   IF (SELECT status FROM app.donation_handover WHERE id=handover)<>'completed' OR (SELECT status FROM app.donation_allocation WHERE id=allocation)<>'handed_over' OR (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>12 OR app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'Full allocation receipt not finalized exactly once';END IF;
   BEGIN PERFORM app.haven_handover_action('organization',handover,'cancel','{"version":9}');RAISE EXCEPTION 'Received stock cancellation accepted';EXCEPTION WHEN check_violation THEN NULL;END;
  END IF;
  IF scenario=3 AND (SELECT status FROM app.donation_need WHERE id=need)<>'fulfilled' THEN RAISE EXCEPTION 'Exactly fully received need was not fulfilled';END IF;
  IF (SELECT count(*) FROM app.haven_handover_receipt WHERE handover_id=handover)<>(CASE WHEN scenario=1 THEN 1 ELSE 2 END) THEN RAISE EXCEPTION 'Receipt event count incorrect';END IF;
 END LOOP;
END $$;
SELECT 'PASS: arrangement, rescheduling, role/source isolation, recipient-only partial/full receipt, idempotency, excess denial, exact stock/hold accounting, discrepancy and net cancellation' result;
