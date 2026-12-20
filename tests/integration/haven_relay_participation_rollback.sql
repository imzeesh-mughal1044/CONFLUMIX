-- Run only after the exact approved RELAY migration; caller always rolls back.
DO $$
DECLARE o app.haven_listing_opportunity%ROWTYPE; n app.donation_need%ROWTYPE; l app.reuse_listing%ROWTYPE;
 need uuid:=gen_random_uuid(); listing uuid:=gen_random_uuid(); opportunity uuid:=gen_random_uuid(); sponsorship uuid:=gen_random_uuid(); donor uuid; recipient uuid; sponsor uuid; reservation uuid:=gen_random_uuid(); commercial_order uuid:=gen_random_uuid(); commercial_payment uuid:=gen_random_uuid(); seller_store uuid;
BEGIN
 IF to_regprocedure('app.haven_public_relay_sponsorships(uuid)') IS NULL THEN RAISE EXCEPTION 'RELAY migration approval/application required';END IF;
 PERFORM set_config('app.haven_matching','on',true);
 SELECT x.* INTO o FROM app.haven_listing_opportunity x JOIN app.reuse_listing r ON r.id=x.reuse_listing_id WHERE x.mode='reuse' AND x.active AND x.eligibility='eligible' AND r.owner_user_id IS NULL AND 'delivery'=ANY(r.handover_methods) AND 'safepay'=ANY(r.payment_methods) ORDER BY x.id LIMIT 1;
 IF o.id IS NULL THEN RAISE EXCEPTION 'Professional compatible delivery/Safepay template required';END IF;
 SELECT * INTO l FROM app.reuse_listing WHERE id=o.reuse_listing_id;SELECT * INTO n FROM app.donation_need WHERE id=o.need_id;
 donor=o.seller_user_id;SELECT created_by INTO recipient FROM app.organization WHERE id=n.organization_id;SELECT id INTO sponsor FROM app.app_user WHERE status='active' AND id NOT IN(donor,recipient) ORDER BY id LIMIT 1;
 PERFORM set_config('app.haven_actor',recipient::text,true);
 INSERT INTO app.donation_need SELECT(jsonb_populate_record(NULL::app.donation_need,to_jsonb(n)||jsonb_build_object('id',need,'client_request_id',gen_random_uuid(),'quantity_required',8,'quantity_fulfilled',0,'status','published','needed_by',NULL,'version',1,'created_at',now(),'updated_at',now()))).*;
 INSERT INTO app.reuse_listing SELECT(jsonb_populate_record(NULL::app.reuse_listing,to_jsonb(l)||jsonb_build_object('id',listing,'item_id',NULL,'slug','rollback-'||listing,'quantity',5,'status','active','availability','available','version',1,'created_at',now(),'updated_at',now()))).*;
 INSERT INTO app.haven_listing_opportunity SELECT(jsonb_populate_record(NULL::app.haven_listing_opportunity,to_jsonb(o)||jsonb_build_object('id',opportunity,'need_id',need,'reuse_listing_id',listing,'decision','undecided','evaluated_at',now(),'sponsorship_enabled',false,'sponsorship_quantity',NULL,'sponsorship_fingerprint',NULL,'sponsorship_enabled_at',NULL,'evidence',o.evidence||jsonb_build_object('disclosure',jsonb_build_object('condition',l.condition,'description',l.seller_notes,'defects',l.defects)::text)))).*;
 BEGIN UPDATE app.haven_listing_opportunity SET sponsorship_enabled=true,sponsorship_quantity=2,sponsorship_fingerprint=fingerprint,sponsorship_enabled_at=now() WHERE id=opportunity;RAISE EXCEPTION 'Recipient enabled seller participation';EXCEPTION WHEN insufficient_privilege THEN NULL;END;
 PERFORM set_config('app.haven_actor',donor::text,true);
 UPDATE app.haven_listing_opportunity SET sponsorship_enabled=true,sponsorship_quantity=2,sponsorship_fingerprint=fingerprint,sponsorship_enabled_at=now() WHERE id=opportunity;
 IF NOT EXISTS(SELECT 1 FROM app.haven_public_relay_sponsorships(need) WHERE opportunity_id=opportunity AND listing_id=listing AND maximum_quantity=2) THEN RAISE EXCEPTION 'Enabled public projection absent';END IF;
 IF (SELECT quantity FROM app.reuse_listing WHERE id=listing)<>5 OR app.haven_reserved_need_quantity(need)<>0 THEN RAISE EXCEPTION 'Consent reserved supply';END IF;
 IF (SELECT count(*) FROM app.haven_relay_seller_sponsorships(sponsor))<>0 THEN RAISE EXCEPTION 'Spoofed seller projection';END IF;
 PERFORM set_config('app.haven_actor',sponsor::text,true);
 BEGIN UPDATE app.haven_listing_opportunity SET sponsorship_quantity=3 WHERE id=opportunity;RAISE EXCEPTION 'Outsider changed consent';EXCEPTION WHEN insufficient_privilege THEN NULL;END;
 BEGIN INSERT INTO app.haven_sponsorship(id,sponsor_user_id,recipient_user_id,organization_id,need_id,mode,listing_id,quantity,client_request_id,request_digest)VALUES(gen_random_uuid(),sponsor,recipient,n.organization_id,need,'reuse',listing,1,gen_random_uuid(),repeat('a',64));RAISE EXCEPTION 'Missing consent reference accepted';EXCEPTION WHEN check_violation THEN NULL;END;
 BEGIN INSERT INTO app.haven_sponsorship(id,sponsor_user_id,recipient_user_id,organization_id,need_id,mode,listing_id,quantity,client_request_id,request_digest,participation_opportunity_id)VALUES(gen_random_uuid(),sponsor,recipient,n.organization_id,need,'reuse',listing,3,gen_random_uuid(),repeat('a',64),opportunity);RAISE EXCEPTION 'Consent cap bypass';EXCEPTION WHEN check_violation THEN NULL;END;
 INSERT INTO app.haven_sponsorship(id,sponsor_user_id,recipient_user_id,organization_id,need_id,mode,listing_id,quantity,client_request_id,request_digest,participation_opportunity_id)VALUES(sponsorship,sponsor,recipient,n.organization_id,need,'reuse',listing,1,gen_random_uuid(),repeat('a',64),opportunity);
 IF app.haven_reserved_need_quantity(need)<>0 OR (SELECT quantity FROM app.reuse_listing WHERE id=listing)<>5 THEN RAISE EXCEPTION 'Pending sponsorship reserved stock';END IF;
 PERFORM set_config('app.haven_actor',donor::text,true);
 IF NOT EXISTS(SELECT 1 FROM app.haven_relay_seller_sponsorships(donor) x WHERE x->>'id'=sponsorship::text AND NOT x?'delivery_snapshot' AND NOT x?'sponsor_user_id') THEN RAISE EXCEPTION 'Own seller redacted history absent';END IF;
 -- Simulate the existing direct commercial reservation/order/payment records, never provider HTTP.
 PERFORM set_config('app.haven_actor',recipient::text,true);
 UPDATE app.haven_sponsorship SET state='approved',version=2,recipient_consent_at=now(),delivery_city='Lahore',delivery_snapshot='{"recipientName":"Rollback recipient","line1":"Rollback-only delivery"}' WHERE id=sponsorship;
 PERFORM set_config('app.haven_actor',sponsor::text,true);
 SELECT id INTO seller_store FROM app.store WHERE seller_profile_id=l.seller_profile_id AND mode='reuse' AND status='active' LIMIT 1;
 INSERT INTO app.reuse_reservation(id,listing_id,holder_user_id,seller_user_id,status,expires_at,source,agreed_price,original_asking_price,reserved_quantity)
 VALUES(reservation,listing,sponsor,donor,'active',now()+interval '24 hours','direct',l.asking_price,l.asking_price,1);
 UPDATE app.reuse_listing SET status='reserved',version=version+1 WHERE id=listing;
 IF NOT app.haven_relay_sponsorship_consent(need,listing,opportunity,1) THEN RAISE EXCEPTION 'Own checkout reservation invalidated seller consent';END IF;
 INSERT INTO app.reuse_transaction(id,reference,listing_id,reservation_id,buyer_user_id,seller_user_id,store_id,agreed_price,original_asking_price,title_snapshot,condition_snapshot,quantity,status,payment_state,payment_method,delivery_method,delivery_charge,total,checkout_key,checkout_digest,address_snapshot,recipient_name_snapshot,contact_email_snapshot,contact_phone_snapshot)
 VALUES(commercial_order,'RB-'||commercial_order,listing,reservation,sponsor,donor,seller_store,l.asking_price,l.asking_price,l.title,l.condition,1,'pending','pending_sandbox','safepay_sandbox','seller_delivery',0,l.asking_price,gen_random_uuid(),repeat('e',64),'{"line1":"Rollback-only delivery"}','Rollback recipient','test@example.invalid','+923001234567');
 UPDATE app.reuse_listing SET quantity=quantity-1,status='active',version=version+1 WHERE id=listing;
 UPDATE app.reuse_reservation SET status='completed',released_at=now(),release_reason='Rollback-only checkout',version=version+1 WHERE id=reservation;
 PERFORM set_config('app.haven_sponsor_need_version','1',true);
 UPDATE app.haven_sponsorship SET state='ordered',version=3,reuse_transaction_id=commercial_order WHERE id=sponsorship;
 IF app.haven_reserved_need_quantity(need)<>1 OR (SELECT quantity FROM app.reuse_listing WHERE id=listing)<>4 THEN RAISE EXCEPTION 'Commercial/need hold mismatch';END IF;
 INSERT INTO app.payment(id,mode,subject_type,subject_id,payer_user_id,method,state,amount_minor)VALUES(commercial_payment,'reuse','reuse_transaction',commercial_order,sponsor,'safepay_sandbox','pending_sandbox',round(l.asking_price*100)::bigint);
 UPDATE app.payment SET state='sandbox_confirmed' WHERE id=commercial_payment;
 IF (SELECT state FROM app.haven_sponsorship WHERE id=sponsorship)<>'sandbox_confirmed' OR (SELECT state FROM app.haven_sponsorship_allocation WHERE sponsorship_id=sponsorship)<>'funded' THEN RAISE EXCEPTION 'Simulated payment did not fund exact sponsorship';END IF;
 IF (SELECT buyer_user_id FROM app.reuse_transaction WHERE id=commercial_order)<>sponsor OR (SELECT recipient_name_snapshot FROM app.reuse_transaction WHERE id=commercial_order)<>'Rollback recipient' THEN RAISE EXCEPTION 'Sponsor/recipient identities confused';END IF;
 IF (SELECT quantity_fulfilled FROM app.donation_need WHERE id=need)<>0 THEN RAISE EXCEPTION 'Payment became receipt';END IF;
 PERFORM set_config('app.haven_actor',donor::text,true);
 UPDATE app.reuse_listing SET defects=array_append(defects,'Rollback-only changed disclosure'),version=version+1 WHERE id=listing;
 IF EXISTS(SELECT 1 FROM app.haven_public_relay_sponsorships(need) WHERE opportunity_id=opportunity) OR app.haven_relay_sponsorship_consent(need,listing,opportunity,1) THEN RAISE EXCEPTION 'Changed disclosure retained consent';END IF;
 UPDATE app.haven_listing_opportunity SET decision='declined',sponsorship_enabled=false WHERE id=opportunity;
 UPDATE app.haven_listing_opportunity SET decision='interested' WHERE id=opportunity;
 IF (SELECT sponsorship_enabled FROM app.haven_listing_opportunity WHERE id=opportunity) THEN RAISE EXCEPTION 'Reconsider silently enabled participation';END IF;
END $$;
