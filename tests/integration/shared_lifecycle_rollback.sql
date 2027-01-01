-- Hosted integration acceptance using the actual restricted API database role.
-- No provider calls. All fixtures and attempted source changes are rolled back.
-- Requires existing eligible completed acquisitions; fails instead of inventing them.
BEGIN;
SET LOCAL statement_timeout='20s';
SET LOCAL lock_timeout='3s';
SET LOCAL ROLE conflumix_api_login;
DO $test$
DECLARE src record; tid uuid; dest uuid; other_owner uuid; req uuid; category uuid; locality uuid;
 checks text[]:=ARRAY[]::text[]; n integer; source_count integer:=0; msg text;
BEGIN
 FOR src IN
  -- Select one deterministic source per mode; additional genuine acquisitions
  -- must not enlarge this rollback fixture population or invalidate its count.
  (SELECT i.id,'trove'::text AS mode,o.buyer_user_id AS owner,i.quantity,o.id AS order_id
  FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
  WHERE o.status='completed' AND o.completed_at IS NOT NULL AND i.listing_id IS NOT NULL AND o.inventory_restored_at IS NULL
   AND EXISTS(SELECT 1 FROM app.shipment s WHERE s.order_id=o.id AND s.status='delivered')
   AND (o.payment_method='cod' AND o.payment_state='offline_recorded' OR o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed')
   AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.order_item_id=i.id)
   AND NOT EXISTS(SELECT 1 FROM app.trove_refund_resolution r WHERE r.order_id=o.id)
  ORDER BY i.id LIMIT 1)
  UNION ALL
  (SELECT t.id,'reuse',t.buyer_user_id,t.quantity,NULL::uuid FROM app.reuse_transaction t
  WHERE t.status='completed' AND t.completed_at IS NOT NULL AND t.payment_state IN ('offline_recorded','sandbox_confirmed')
   AND t.inventory_restored_at IS NULL AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.reuse_transaction_id=t.id)
   AND NOT EXISTS(SELECT 1 FROM app.reuse_refund_resolution r WHERE r.transaction_id=t.id)
  ORDER BY t.id LIMIT 1)
 LOOP
  source_count:=source_count+1;
  SELECT id INTO other_owner FROM app.app_user WHERE id<>src.owner LIMIT 1;
  IF other_owner IS NULL THEN RAISE EXCEPTION 'Second persisted account required';END IF;
  req:=gen_random_uuid();
  PERFORM set_config('app.lifecycle_actor','',true);
  BEGIN
   INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
   VALUES(src.owner,src.mode,src.id,'haven',src.quantity,req,'{}');
   RAISE EXCEPTION 'Missing actor unexpectedly accepted';
  EXCEPTION WHEN insufficient_privilege THEN checks:=array_append(checks,src.mode||':missing actor denied');END;
  PERFORM set_config('app.lifecycle_actor',src.owner::text,true);
  PERFORM set_config('app.haven_actor',src.owner::text,true);
  INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
  VALUES(src.owner,src.mode,src.id,'haven',src.quantity,req,jsonb_build_object('test','rollback-only','quantity',src.quantity)) RETURNING id INTO tid;
  IF NOT EXISTS(SELECT 1 FROM app.acquisition_transition WHERE id=tid) THEN RAISE EXCEPTION 'Owner cannot read';END IF;
  checks:=array_append(checks,src.mode||':owner create/read');
  PERFORM set_config('app.lifecycle_actor',other_owner::text,true);
  IF EXISTS(SELECT 1 FROM app.acquisition_transition WHERE id=tid) THEN RAISE EXCEPTION 'Other owner can read';END IF;
  UPDATE app.acquisition_transition SET state='cancelled' WHERE id=tid;
  GET DIAGNOSTICS n=ROW_COUNT;
  IF n<>0 THEN RAISE EXCEPTION 'Other owner can update';END IF;
  BEGIN
   INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
   VALUES(src.owner,src.mode,src.id,'haven',1,gen_random_uuid(),'{}');
   RAISE EXCEPTION 'Forged owner accepted';
  EXCEPTION WHEN insufficient_privilege THEN checks:=array_append(checks,src.mode||':other owner read/update/insert denied');END;
  PERFORM set_config('app.lifecycle_actor',src.owner::text,true);
  BEGIN
   INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
   VALUES(src.owner,src.mode,src.id,'haven',1,gen_random_uuid(),'{}');
   RAISE EXCEPTION 'Overcommitted source accepted';
  EXCEPTION WHEN check_violation THEN
   IF SQLERRM<>'Acquisition unavailable or quantity exhausted' THEN RAISE;END IF;
   checks:=array_append(checks,src.mode||':quantity exhausted denied');
  END;
  BEGIN
   INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot,state)
   VALUES(src.owner,src.mode,src.id,'haven',1,req,'{}','cancelled');
   RAISE EXCEPTION 'Duplicate request accepted';
  EXCEPTION WHEN unique_violation THEN checks:=array_append(checks,src.mode||':duplicate request denied');END;
  BEGIN
   UPDATE app.acquisition_transition SET quantity=quantity+1 WHERE id=tid;
   RAISE EXCEPTION 'Provenance quantity mutable';
  EXCEPTION WHEN insufficient_privilege THEN checks:=array_append(checks,src.mode||':provenance column privilege enforced');END;
  BEGIN
   UPDATE app.acquisition_transition SET state='linked',destination_id=gen_random_uuid() WHERE id=tid;
   RAISE EXCEPTION 'Missing destination accepted';
  EXCEPTION WHEN check_violation THEN
   IF SQLERRM<>'Owned compatible destination draft required' THEN RAISE;END IF;
   checks:=array_append(checks,src.mode||':missing destination denied');
  END;
  SELECT id INTO category FROM ref.category WHERE mode='haven' AND is_active LIMIT 1;
  SELECT id INTO locality FROM ref.locality LIMIT 1;
  dest:=gen_random_uuid();
  INSERT INTO app.donation_resource(id,donor_user_id,category_id,title,slug,description,condition,total_quantity,available_quantity,donor_type,client_request_id,locality_id,handover_method)
  VALUES(dest,src.owner,category,'Rollback lifecycle verification',dest::text,'Temporary database acceptance fixture; never committed.','good_functional',src.quantity,src.quantity,'individual',gen_random_uuid(),locality,'Collection');
  UPDATE app.acquisition_transition SET state='linked',destination_id=dest WHERE id=tid;
  checks:=array_append(checks,src.mode||':owned HAVEN draft linked');
  BEGIN
   UPDATE app.donation_resource SET total_quantity=total_quantity+1,available_quantity=available_quantity+1,version=version+1 WHERE id=dest;
   RAISE EXCEPTION 'Destination quantity edit accepted';
  EXCEPTION WHEN check_violation THEN
   IF SQLERRM<>'Linked destination ownership/quantity mismatch' THEN RAISE;END IF;
   checks:=array_append(checks,src.mode||':destination quantity mutation denied');
  END;
  BEGIN
   UPDATE app.acquisition_transition SET state='cancelled' WHERE id=tid;
   RAISE EXCEPTION 'Direct linked cancellation accepted';
  EXCEPTION WHEN check_violation THEN
   IF SQLERRM<>'Withdraw the destination using its existing management workflow first' THEN RAISE;END IF;
   checks:=array_append(checks,src.mode||':direct linked cancellation denied');
  END;
  BEGIN
   IF src.mode='trove' THEN
    UPDATE app.sales_order SET inventory_restored_at=now() WHERE id=src.order_id;
   ELSE
    UPDATE app.reuse_transaction SET inventory_restored_at=now() WHERE id=src.id;
   END IF;
   RAISE EXCEPTION 'Source inventory restoration accepted';
  EXCEPTION WHEN check_violation THEN
   IF SQLERRM<>'Acquisition quantity or return/refund eligibility changed' THEN RAISE;END IF;
   checks:=array_append(checks,src.mode||':source inventory restoration denied');
  END;
  BEGIN
   INSERT INTO app.return_request(order_id,order_item_id,reuse_transaction_id,quantity,reason_code)
   VALUES(src.order_id,CASE WHEN src.mode='trove' THEN src.id END,CASE WHEN src.mode='reuse' THEN src.id END,1,'other');
   RAISE EXCEPTION 'Source return accepted while committed';
  EXCEPTION WHEN check_violation THEN
   IF SQLERRM<>'Acquisition quantity or return/refund eligibility changed' THEN RAISE;END IF;
   checks:=array_append(checks,src.mode||':source return denied while committed');
  END;
  UPDATE app.donation_resource SET status='active',version=version+1 WHERE id=dest;
  IF NOT EXISTS(SELECT 1 FROM app.donation_resource WHERE id=dest AND status='active' AND published_at IS NOT NULL) THEN RAISE EXCEPTION 'Publication failed';END IF;
  checks:=array_append(checks,src.mode||':publication retains provenance');
  UPDATE app.donation_resource SET status='archived',version=version+1 WHERE id=dest;
  IF NOT EXISTS(SELECT 1 FROM app.acquisition_transition WHERE id=tid AND state='cancelled' AND destination_id=dest) THEN RAISE EXCEPTION 'Withdrawal lost provenance';END IF;
  checks:=array_append(checks,src.mode||':withdrawal releases quantity and retains destination');
  INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
  VALUES(src.owner,src.mode,src.id,'haven',src.quantity,gen_random_uuid(),'{}') RETURNING id INTO tid;
  UPDATE app.acquisition_transition SET state='cancelled' WHERE id=tid;
  checks:=array_append(checks,src.mode||':released quantity reusable and pending cancellation');
  IF src.mode='trove' THEN
   INSERT INTO app.acquisition_transition(owner_user_id,source_mode,source_id,target_mode,quantity,request_id,source_snapshot)
   VALUES(src.owner,src.mode,src.id,'reuse',1,gen_random_uuid(),'{}') RETURNING id INTO tid;
   dest:=gen_random_uuid();
   INSERT INTO app.reuse_listing(id,owner_user_id,title,slug,description,asking_price,condition,classification,seller_type,quantity)
   VALUES(dest,src.owner,'Rollback lifecycle verification',dest::text,'Temporary database acceptance fixture; never committed.',1,'good','pre_owned','individual',1);
   UPDATE app.acquisition_transition SET state='linked',destination_id=dest WHERE id=tid;
   DELETE FROM app.reuse_listing WHERE id=dest;
   IF NOT EXISTS(SELECT 1 FROM app.acquisition_transition WHERE id=tid AND state='cancelled' AND destination_id=dest) THEN RAISE EXCEPTION 'Draft deletion lost provenance';END IF;
   checks:=array_append(checks,'trove:RELAY draft linking/deletion retains provenance');
  END IF;
 END LOOP;
 IF source_count<>2 THEN RAISE EXCEPTION 'Expected two existing eligible source fixtures, got %',source_count;END IF;
 PERFORM set_config('app.lifecycle_test_results',to_jsonb(checks)::text,true);
END $test$;
SELECT jsonb_build_object('role',current_user,'checks',current_setting('app.lifecycle_test_results')::jsonb,'rollback_only',true) AS result;
ROLLBACK;
