-- Append inside the pending schema transaction BEFORE its final ROLLBACK.
-- Cloned fixture rows are never committed; existing business rows are read only.
DO $$
DECLARE n app.donation_need%ROWTYPE; r app.donation_resource%ROWTYPE;
 donor uuid; recipient uuid; resource uuid:=gen_random_uuid(); need uuid:=gen_random_uuid(); claim uuid:=gen_random_uuid(); held uuid;
 finance uuid:=gen_random_uuid(); test_payment uuid:=gen_random_uuid();
BEGIN
 SELECT d.* INTO n FROM app.donation_need d WHERE d.status='published' AND app.haven_public_organization_eligible(d.organization_id) LIMIT 1;
 IF n.id IS NULL THEN RAISE EXCEPTION 'Fixture dependency: eligible published need required'; END IF;
 SELECT created_by INTO recipient FROM app.organization WHERE id=n.organization_id;
 SELECT id INTO donor FROM app.app_user WHERE status='active' AND id<>recipient ORDER BY id LIMIT 1;
 IF donor IS NULL THEN RAISE EXCEPTION 'Fixture dependency: second active account required'; END IF;
 SELECT * INTO r FROM app.donation_resource WHERE status='active' LIMIT 1;
 IF r.id IS NULL THEN RAISE EXCEPTION 'Fixture dependency: active resource template required'; END IF;
 PERFORM set_config('app.haven_actor',recipient::text,true);
 INSERT INTO app.donation_need SELECT (jsonb_populate_record(NULL::app.donation_need,to_jsonb(n)||jsonb_build_object(
  'id',need,'client_request_id',gen_random_uuid(),'version',1,'quantity_required',8,'quantity_fulfilled',0,
  'approved_by',NULL,'approved_at',NULL,'status','published','needed_by',NULL,'created_at',now(),'updated_at',now()))).*;
 PERFORM set_config('app.haven_actor',donor::text,true);
 INSERT INTO app.donation_resource SELECT (jsonb_populate_record(NULL::app.donation_resource,to_jsonb(r)||jsonb_build_object(
  'id',resource,'donor_user_id',donor,'donor_type','individual','donor_organization_id',NULL,'item_id',NULL,
  'client_request_id',gen_random_uuid(),'version',1,'total_quantity',5,'available_quantity',5,
  'category_id',n.category_id,'unit',n.unit,'status','active','availability','available','created_at',now(),'updated_at',now()))).*;
 INSERT INTO app.donation_claim(id,resource_id,claimant_user_id,organization_id,requested_quantity,intended_use,
  direction,need_id,source_mode,source_owner_user_id,created_by_user_id,category_id,unit,client_request_id,consent_digest,consent_snapshot,source_snapshot)
 VALUES(claim,resource,recipient,n.organization_id,5,'Rollback-only validation of real contribution constraints',
  'donor_offer',need,'haven',donor,donor,n.category_id,n.unit,gen_random_uuid(),repeat('a',64),'{}','{}');
 IF (SELECT available_quantity FROM app.donation_resource WHERE id=resource)<>5 THEN RAISE EXCEPTION 'Pending request reserved supply'; END IF;
 IF NOT(SELECT rolsuper OR rolbypassrls FROM pg_roles WHERE rolname=current_user) THEN
  PERFORM set_config('app.haven_actor',gen_random_uuid()::text,true);
  IF EXISTS(SELECT 1 FROM app.donation_claim WHERE id=claim) OR EXISTS(SELECT 1 FROM app.donation_claim_event WHERE claim_id=claim)
   THEN RAISE EXCEPTION 'Unrelated actor can read private claim/history'; END IF;
  PERFORM set_config('app.haven_actor',donor::text,true);
 END IF;
 BEGIN
  UPDATE app.donation_claim SET status='approved',approved_quantity=3,review_outcome='approved',decided_by=donor,decided_at=now(),version=2 WHERE id=claim;
  RAISE EXCEPTION 'Unauthorized donor review accepted';
 EXCEPTION WHEN insufficient_privilege THEN NULL; END;
 PERFORM set_config('app.haven_actor',recipient::text,true);
 UPDATE app.donation_claim SET status='approved',approved_quantity=3,review_outcome='approved',decided_by=recipient,decided_at=now(),version=2 WHERE id=claim;
 INSERT INTO app.donation_allocation(claim_id,need_id,quantity,allocated_by) VALUES(claim,need,3,recipient) RETURNING id INTO held;
 IF (SELECT available_quantity FROM app.donation_resource WHERE id=resource)<>2 THEN RAISE EXCEPTION 'Approved allocation did not reserve exact supply'; END IF;
 IF app.haven_reserved_need_quantity(need)<>3 THEN RAISE EXCEPTION 'Need reservation aggregate incorrect'; END IF;
 IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 THEN RAISE EXCEPTION 'Allocation incorrectly recorded receipt'; END IF;
 UPDATE app.donation_claim SET status='cancelled',version=3 WHERE id=claim;
 UPDATE app.donation_allocation SET status='cancelled' WHERE id=held;
 IF (SELECT available_quantity FROM app.donation_resource WHERE id=resource)<>5 THEN RAISE EXCEPTION 'Cancellation did not release exact supply'; END IF;
 IF app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'Cancelled quantity remains held'; END IF;
 BEGIN
  UPDATE app.donation_allocation SET status='cancelled' WHERE id=held;
  RAISE EXCEPTION 'Duplicate release accepted';
 EXCEPTION WHEN check_violation THEN NULL; END;
 IF (SELECT available_quantity FROM app.donation_resource WHERE id=resource)<>5 THEN RAISE EXCEPTION 'Duplicate release changed supply'; END IF;
 IF NOT EXISTS(SELECT 1 FROM app.haven_resource_event WHERE resource_id=resource AND version=3 AND actor_user_id=recipient) THEN RAISE EXCEPTION 'Allocation reviewer history missing'; END IF;
 PERFORM set_config('app.haven_actor',donor::text,true);
 INSERT INTO app.haven_financial_contribution(id,contributor_user_id,recipient_user_id,organization_id,need_id,mechanism,basis_definition,amount_minor,consent_digest,consent_snapshot,client_request_id)
 VALUES(finance,donor,recipient,n.organization_id,need,'direct_money','Rollback-only independent contribution test',10000,repeat('b',64),'{}',gen_random_uuid());
 BEGIN
  UPDATE app.haven_financial_contribution SET state='sandbox_confirmed' WHERE id=finance;
  RAISE EXCEPTION 'Financial intent fabricated confirmation';
 EXCEPTION WHEN check_violation THEN NULL; END;
 INSERT INTO app.payment(id,mode,subject_type,subject_id,haven_contribution_id,payer_user_id,method,state,amount_minor,currency)
 VALUES(test_payment,'haven','haven_contribution',finance,finance,donor,'safepay_sandbox','pending_sandbox',10000,'PKR');
 IF (SELECT state FROM app.haven_financial_contribution WHERE id=finance)<>'pending_payment' THEN RAISE EXCEPTION 'Payment/intent synchronization failed'; END IF;
 BEGIN
  INSERT INTO app.payment_attempt(payment_id,haven_contribution_id,provider,environment,state,amount_minor,currency)
  VALUES(test_payment,finance,'safepay','sandbox','initializing',10001,'PKR');
  RAISE EXCEPTION 'Payment attempt amount mismatch accepted';
 EXCEPTION WHEN foreign_key_violation THEN NULL; END;
 INSERT INTO app.payment_attempt(payment_id,haven_contribution_id,provider,environment,state,amount_minor,currency)
 VALUES(test_payment,finance,'safepay','sandbox','initializing',10000,'PKR');
 UPDATE app.payment SET state='sandbox_confirmed' WHERE id=test_payment;
 IF (SELECT state FROM app.haven_financial_contribution WHERE id=finance)<>'sandbox_confirmed' THEN RAISE EXCEPTION 'Shared payment confirmation not reflected'; END IF;
 BEGIN
  UPDATE app.payment SET state='sandbox_failed' WHERE id=test_payment;
  RAISE EXCEPTION 'Confirmed HAVEN payment downgraded';
 EXCEPTION WHEN check_violation THEN NULL; END;
 IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 OR app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'Money changed physical quantity'; END IF;
END $$;
