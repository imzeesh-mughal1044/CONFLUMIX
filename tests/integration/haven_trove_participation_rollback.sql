-- Restricted runtime, one transaction; copies only, never committed.
DO $$
DECLARE n app.donation_need%ROWTYPE; p app.product_listing%ROWTYPE; o app.haven_listing_opportunity%ROWTYPE;
 need uuid:=gen_random_uuid(); product uuid:=gen_random_uuid(); opportunity uuid:=gen_random_uuid();
 claim uuid:=gen_random_uuid(); allocation uuid; finance uuid:=gen_random_uuid(); test_payment uuid:=gen_random_uuid(); sponsorship uuid:=gen_random_uuid(); sponsored_order uuid:=gen_random_uuid(); commercial_payment uuid:=gen_random_uuid(); donor uuid; recipient uuid; sponsor uuid;
BEGIN
 PERFORM set_config('app.haven_matching','on',true);
 SELECT * INTO o FROM app.haven_listing_opportunity WHERE mode='trove' AND active AND eligibility='eligible' LIMIT 1;
 IF o.id IS NULL THEN RAISE EXCEPTION 'Eligible TROVE fixture template required'; END IF;
 SELECT * INTO p FROM app.product_listing WHERE id=o.product_listing_id;
 SELECT * INTO n FROM app.donation_need WHERE id=o.need_id;
 donor=o.seller_user_id; SELECT created_by INTO recipient FROM app.organization WHERE id=n.organization_id;
 SELECT id INTO sponsor FROM app.app_user WHERE status='active' AND id NOT IN(donor,recipient) ORDER BY id LIMIT 1;
 IF sponsor IS NULL THEN RAISE EXCEPTION 'Third active account required'; END IF;
 PERFORM set_config('app.haven_actor',recipient::text,true);
 INSERT INTO app.donation_need SELECT (jsonb_populate_record(NULL::app.donation_need,to_jsonb(n)||jsonb_build_object('id',need,'client_request_id',gen_random_uuid(),'quantity_required',8,'quantity_fulfilled',0,'status','published','needed_by',NULL,'version',1,'created_at',now(),'updated_at',now()))).*;
 INSERT INTO app.product_listing SELECT (jsonb_populate_record(NULL::app.product_listing,to_jsonb(p)||jsonb_build_object('id',product,'slug','rollback-'||product,'item_id',NULL,'sku','rollback-'||product,'stock_quantity',5,'version',1,'created_at',now(),'updated_at',now()))).*;
 PERFORM set_config('app.haven_matching','on',true);
 INSERT INTO app.haven_listing_opportunity SELECT (jsonb_populate_record(NULL::app.haven_listing_opportunity,to_jsonb(o)||jsonb_build_object('id',opportunity,'need_id',need,'product_listing_id',product,'decision','undecided','evaluated_at',now(),'sponsorship_enabled',false,'sponsorship_quantity',NULL,'sponsorship_fingerprint',NULL,'sponsorship_enabled_at',NULL))).*;
 BEGIN
  UPDATE app.haven_listing_opportunity SET sponsorship_enabled=true,sponsorship_quantity=2,sponsorship_fingerprint=fingerprint,sponsorship_enabled_at=now() WHERE id=opportunity;
  RAISE EXCEPTION 'Recipient enabled seller participation';
 EXCEPTION WHEN insufficient_privilege THEN NULL; END;
 PERFORM set_config('app.haven_actor',donor::text,true);
 UPDATE app.haven_listing_opportunity SET sponsorship_enabled=true,sponsorship_quantity=2,sponsorship_fingerprint=fingerprint,sponsorship_enabled_at=now() WHERE id=opportunity;
 IF NOT EXISTS(SELECT 1 FROM app.haven_public_trove_sponsorships(need) WHERE opportunity_id=opportunity AND listing_id=product AND maximum_quantity=2) THEN RAISE EXCEPTION 'Public explicit consent missing'; END IF;
 IF (SELECT stock_quantity FROM app.product_listing WHERE id=product)<>5 THEN RAISE EXCEPTION 'Enablement reserved stock'; END IF;
 PERFORM set_config('app.haven_actor',sponsor::text,true);
 BEGIN
  INSERT INTO app.haven_sponsorship(id,sponsor_user_id,recipient_user_id,organization_id,need_id,mode,listing_id,quantity,client_request_id,request_digest)
   VALUES(gen_random_uuid(),sponsor,recipient,n.organization_id,need,'trove',product,1,gen_random_uuid(),repeat('a',64));
  RAISE EXCEPTION 'Sponsorship bypassed seller consent reference';
 EXCEPTION WHEN check_violation THEN NULL; END;
 BEGIN
  INSERT INTO app.haven_sponsorship(id,sponsor_user_id,recipient_user_id,organization_id,need_id,mode,listing_id,quantity,client_request_id,request_digest,participation_opportunity_id)
   VALUES(gen_random_uuid(),sponsor,recipient,n.organization_id,need,'trove',product,3,gen_random_uuid(),repeat('a',64),opportunity);
  RAISE EXCEPTION 'Sponsorship exceeded consent cap';
 EXCEPTION WHEN check_violation THEN NULL; END;
 INSERT INTO app.haven_sponsorship(id,sponsor_user_id,recipient_user_id,organization_id,need_id,mode,listing_id,quantity,client_request_id,request_digest,participation_opportunity_id)
  VALUES(sponsorship,sponsor,recipient,n.organization_id,need,'trove',product,2,gen_random_uuid(),repeat('a',64),opportunity);
 IF (SELECT count(*) FROM app.haven_trove_seller_sponsorships(donor))<>0 THEN RAISE EXCEPTION 'Actor spoofed seller history'; END IF;
 PERFORM set_config('app.haven_actor',donor::text,true);
 IF NOT EXISTS(SELECT 1 FROM app.haven_trove_seller_sponsorships(donor) x WHERE (x->>'id')::uuid=sponsorship AND x->>'state'='requested') THEN RAISE EXCEPTION 'Actual seller sponsorship history missing'; END IF;
 IF EXISTS(SELECT 1 FROM app.haven_trove_seller_sponsorships(donor) x WHERE (x->>'id')::uuid=sponsorship AND (x?'sponsor_user_id' OR x?'delivery_snapshot')) THEN RAISE EXCEPTION 'Seller history leaked private sponsor/address'; END IF;
 UPDATE app.haven_listing_opportunity SET fingerprint=repeat('b',64) WHERE id=opportunity;
 IF EXISTS(SELECT 1 FROM app.haven_public_trove_sponsorships(need)) THEN RAISE EXCEPTION 'Changed evidence kept sponsorship active'; END IF;
 UPDATE app.haven_listing_opportunity SET sponsorship_enabled=false WHERE id=opportunity;
 INSERT INTO app.donation_claim(id,claimant_user_id,organization_id,requested_quantity,intended_use,direction,need_id,source_mode,source_owner_user_id,trove_listing_id,created_by_user_id,category_id,unit,client_request_id,consent_digest,consent_snapshot,source_snapshot)
 VALUES(claim,recipient,n.organization_id,5,'Rollback-only TROVE allocation test','donor_offer',need,'trove',donor,product,donor,n.category_id,n.unit,gen_random_uuid(),repeat('c',64),'{}','{}');
 BEGIN
  UPDATE app.donation_claim SET status='approved',approved_quantity=3,review_outcome='approved',decided_by=donor,decided_at=now(),version=2 WHERE id=claim;
  RAISE EXCEPTION 'Seller self-approved donation';
 EXCEPTION WHEN insufficient_privilege THEN NULL; END;
 PERFORM set_config('app.haven_actor',recipient::text,true);
 UPDATE app.donation_claim SET status='approved',approved_quantity=3,review_outcome='approved',decided_by=recipient,decided_at=now(),version=2 WHERE id=claim;
 INSERT INTO app.donation_allocation(claim_id,need_id,quantity,allocated_by) VALUES(claim,need,3,recipient) RETURNING id INTO allocation;
 IF (SELECT stock_quantity FROM app.product_listing WHERE id=product)<>2 OR app.haven_reserved_need_quantity(need)<>3 THEN RAISE EXCEPTION 'TROVE partial allocation mismatch'; END IF;
 BEGIN
  INSERT INTO app.donation_allocation(claim_id,need_id,quantity,allocated_by) VALUES(claim,need,3,recipient);
  RAISE EXCEPTION 'Duplicate allocation accepted';
 EXCEPTION WHEN unique_violation OR check_violation THEN NULL; END;
 IF (SELECT stock_quantity FROM app.product_listing WHERE id=product)<>2 THEN RAISE EXCEPTION 'Duplicate allocation changed stock'; END IF;
 UPDATE app.donation_claim SET status='cancelled',version=3 WHERE id=claim;
 UPDATE app.donation_allocation SET status='cancelled' WHERE id=allocation;
 BEGIN UPDATE app.donation_allocation SET status='cancelled' WHERE id=allocation; RAISE EXCEPTION 'Duplicate release accepted'; EXCEPTION WHEN check_violation THEN NULL; END;
 IF (SELECT stock_quantity FROM app.product_listing WHERE id=product)<>5 OR app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'TROVE cancellation failed exact release'; END IF;
 IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 THEN RAISE EXCEPTION 'Allocation invented receipt'; END IF;
 PERFORM set_config('app.haven_actor',donor::text,true);
 UPDATE app.haven_listing_opportunity SET sponsorship_enabled=true,sponsorship_quantity=2,sponsorship_fingerprint=fingerprint,sponsorship_enabled_at=now() WHERE id=opportunity;
 PERFORM set_config('app.haven_actor',recipient::text,true);
 UPDATE app.haven_sponsorship SET state='approved',version=2,recipient_consent_at=now(),delivery_city='Lahore',delivery_snapshot='{"recipientName":"Rollback recipient","line1":"Rollback-only delivery"}' WHERE id=sponsorship;
 PERFORM set_config('app.haven_actor',sponsor::text,true);
 INSERT INTO app.sales_order(id,reference,buyer_user_id,seller_profile_id,store_id,status,currency,subtotal,discount_total,total,payment_state,payment_method,checkout_key,checkout_digest,buyer_contact_snapshot,delivery_address_snapshot,store_name_snapshot,reservation_expires_at,recipient_name_snapshot,contact_email_snapshot,contact_phone_snapshot,address_snapshot,delivery_method_snapshot,delivery_charge)
 VALUES(sponsored_order,'RB-'||sponsored_order,sponsor,p.seller_profile_id,p.store_id,'pending','PKR',p.price*2,0,p.price*2,'pending_sandbox','safepay_sandbox',gen_random_uuid(),repeat('e',64),'Rollback contact','Rollback-only delivery','Rollback test store',now()+interval '2 hours','Rollback recipient','test@example.invalid','+923001234567','{"line1":"Rollback-only delivery"}','delivery',0);
 UPDATE app.product_listing SET stock_quantity=stock_quantity-2 WHERE id=product AND stock_quantity>=2;
 INSERT INTO app.sales_order_item(order_id,listing_id,title_snapshot,quantity,unit_price,original_unit_price,subtotal) VALUES(sponsored_order,product,p.title,2,p.price,p.price,p.price*2);
 PERFORM set_config('app.haven_sponsor_need_version','1',true);
 UPDATE app.haven_sponsorship SET state='ordered',version=3,order_id=sponsored_order WHERE id=sponsorship;
 IF app.haven_reserved_need_quantity(need)<>2 OR (SELECT stock_quantity FROM app.product_listing WHERE id=product)<>3 THEN RAISE EXCEPTION 'Sponsored commercial/need hold mismatch'; END IF;
 INSERT INTO app.payment(id,mode,subject_type,subject_id,payer_user_id,method,state,amount_minor) VALUES(commercial_payment,'trove','trove_order',sponsored_order,sponsor,'safepay_sandbox','pending_sandbox',round(p.price*2*100)::bigint);
 UPDATE app.payment SET state='sandbox_confirmed' WHERE id=commercial_payment;
 IF (SELECT state FROM app.haven_sponsorship WHERE id=sponsorship)<>'sandbox_confirmed' THEN RAISE EXCEPTION 'Simulated commercial payment did not confirm sponsorship'; END IF;
 IF (SELECT state FROM app.haven_sponsorship_allocation WHERE sponsorship_id=sponsorship)<>'funded' THEN RAISE EXCEPTION 'Confirmed sponsorship hold not funded'; END IF;
 IF (SELECT buyer_user_id FROM app.sales_order WHERE id=sponsored_order)<>sponsor OR (SELECT recipient_name_snapshot FROM app.sales_order WHERE id=sponsored_order)<>'Rollback recipient' THEN RAISE EXCEPTION 'Sponsor and beneficiary confused'; END IF;
 IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 THEN RAISE EXCEPTION 'Sponsored payment fabricated receipt'; END IF;
 PERFORM set_config('app.haven_actor',donor::text,true);
 INSERT INTO app.haven_financial_contribution(id,contributor_user_id,recipient_user_id,organization_id,need_id,mechanism,basis_definition,amount_minor,consent_digest,consent_snapshot,client_request_id)
 VALUES(finance,donor,recipient,n.organization_id,need,'direct_money','Rollback-only independent TROVE contribution',10125,repeat('d',64),'{"workspace":"trove"}',gen_random_uuid());
 INSERT INTO app.payment(id,mode,subject_type,subject_id,haven_contribution_id,payer_user_id,method,state,amount_minor,currency)
 VALUES(test_payment,'haven','haven_contribution',finance,finance,donor,'safepay_sandbox','pending_sandbox',10125,'PKR');
 IF (SELECT state FROM app.haven_financial_contribution WHERE id=finance)<>'pending_payment' THEN RAISE EXCEPTION 'Shared pending payment synchronization failed'; END IF;
 BEGIN UPDATE app.payment SET amount_minor=1 WHERE id=test_payment; RAISE EXCEPTION 'Payment amount tampering accepted'; EXCEPTION WHEN check_violation THEN NULL; END;
 UPDATE app.payment SET state='sandbox_confirmed' WHERE id=test_payment;
 IF (SELECT state FROM app.haven_financial_contribution WHERE id=finance)<>'sandbox_confirmed' THEN RAISE EXCEPTION 'Simulated payment confirmation synchronization failed'; END IF;
 BEGIN UPDATE app.payment SET state='sandbox_cancelled' WHERE id=test_payment; RAISE EXCEPTION 'Confirmed payment downgraded'; EXCEPTION WHEN check_violation THEN NULL; END;
 IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 THEN RAISE EXCEPTION 'Financial confirmation fabricated receipt'; END IF;
END $$;
