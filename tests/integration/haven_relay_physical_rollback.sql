-- Restricted runtime; entire caller transaction rolls back. No genuine stock changes.
DO $$
DECLARE template app.haven_listing_opportunity%ROWTYPE; l app.reuse_listing%ROWTYPE; n app.donation_need%ROWTYPE;
 need uuid; listing uuid; claim uuid; held uuid; donor uuid; recipient uuid; community boolean;
BEGIN
 FOREACH community IN ARRAY ARRAY[false,true] LOOP
  IF community AND current_setting('app.haven_relay_test_professional_only',true)='on' THEN CONTINUE; END IF;
  PERFORM set_config('app.haven_matching','on',true);
  SELECT o.* INTO template FROM app.haven_listing_opportunity o JOIN app.reuse_listing x ON x.id=o.reuse_listing_id WHERE o.mode='reuse' AND o.active AND o.eligibility='eligible' AND (x.owner_user_id IS NOT NULL)=community LIMIT 1;
  IF template.id IS NULL THEN RAISE EXCEPTION 'Both RELAY mode templates required'; END IF;
  SELECT * INTO l FROM app.reuse_listing WHERE id=template.reuse_listing_id;
  SELECT * INTO n FROM app.donation_need WHERE id=template.need_id;
  donor=template.seller_user_id;SELECT created_by INTO recipient FROM app.organization WHERE id=n.organization_id;
  need=gen_random_uuid();listing=gen_random_uuid();claim=gen_random_uuid();
  PERFORM set_config('app.haven_actor',recipient::text,true);
  INSERT INTO app.donation_need SELECT(jsonb_populate_record(NULL::app.donation_need,to_jsonb(n)||jsonb_build_object('id',need,'client_request_id',gen_random_uuid(),'quantity_required',8,'quantity_fulfilled',0,'status','published','needed_by',NULL,'version',1,'created_at',now(),'updated_at',now()))).*;
  INSERT INTO app.reuse_listing SELECT(jsonb_populate_record(NULL::app.reuse_listing,to_jsonb(l)||jsonb_build_object('id',listing,'item_id',NULL,'slug','rollback-'||listing,'quantity',CASE WHEN community THEN 1 ELSE 5 END,'status','active','availability','available','version',1,'created_at',now(),'updated_at',now()))).*;
  PERFORM set_config('app.haven_actor',donor::text,true);
  INSERT INTO app.donation_claim(id,need_id,reuse_listing_id,claimant_user_id,organization_id,requested_quantity,intended_use,direction,source_mode,source_owner_user_id,created_by_user_id,category_id,unit,client_request_id,consent_digest,consent_snapshot,source_snapshot)
   VALUES(claim,need,listing,recipient,n.organization_id,CASE WHEN community THEN 1 ELSE 4 END,'RELAY rollback condition/ownership acceptance','donor_offer','reuse',donor,donor,n.category_id,n.unit,gen_random_uuid(),repeat('a',64),jsonb_build_object('condition',l.condition,'ownershipConfirmed',true,'conditionConfirmed',true),'{}');
  IF (SELECT quantity FROM app.reuse_listing WHERE id=listing)<>(CASE WHEN community THEN 1 ELSE 5 END) THEN RAISE EXCEPTION 'Pending offer changed availability'; END IF;
  BEGIN UPDATE app.donation_claim SET status='approved',approved_quantity=1,review_outcome='approved',decided_by=donor,decided_at=now(),version=2 WHERE id=claim;RAISE EXCEPTION 'Donor self-approval';EXCEPTION WHEN insufficient_privilege THEN NULL;END;
  PERFORM set_config('app.haven_actor',recipient::text,true);
  UPDATE app.donation_claim SET status='approved',approved_quantity=1,review_outcome='approved',decided_by=recipient,decided_at=now(),version=2 WHERE id=claim;
  INSERT INTO app.donation_allocation(claim_id,need_id,quantity,allocated_by)VALUES(claim,need,1,recipient) RETURNING id INTO held;
  IF (SELECT quantity FROM app.reuse_listing WHERE id=listing)<>(CASE WHEN community THEN 1 ELSE 4 END) THEN RAISE EXCEPTION 'Exact allocation failed';END IF;
  IF community AND (SELECT status FROM app.reuse_listing WHERE id=listing)<>'reserved' THEN RAISE EXCEPTION 'Allocated indivisible community item remained active';END IF;
  BEGIN INSERT INTO app.donation_allocation(claim_id,need_id,quantity,allocated_by)VALUES(claim,need,1,recipient);RAISE EXCEPTION 'Duplicate allocation';EXCEPTION WHEN unique_violation OR check_violation THEN NULL;END;
  IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 THEN RAISE EXCEPTION 'Allocation became receipt';END IF;
  UPDATE app.donation_claim SET status='cancelled',version=3 WHERE id=claim;
  UPDATE app.donation_allocation SET status='cancelled' WHERE id=held;
  BEGIN UPDATE app.donation_allocation SET status='cancelled' WHERE id=held;RAISE EXCEPTION 'Repeated release accepted';EXCEPTION WHEN check_violation THEN NULL;END;
  IF (SELECT quantity FROM app.reuse_listing WHERE id=listing)<>(CASE WHEN community THEN 1 ELSE 5 END) OR app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'Release/restoration was not exact once';END IF;
  IF community AND (SELECT status FROM app.reuse_listing WHERE id=listing)<>'active' THEN RAISE EXCEPTION 'Community availability not restored';END IF;
 END LOOP;
END $$;
