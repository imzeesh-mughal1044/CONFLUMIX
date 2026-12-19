-- REVIEW ONLY. Requires explicit lead approval before applying through Supabase MCP.
-- Reuses the existing opportunity consent columns and sponsorship foreign key.
ALTER TABLE app.haven_listing_opportunity DROP CONSTRAINT ck_haven_sponsor_consent;
ALTER TABLE app.haven_listing_opportunity ADD CONSTRAINT ck_haven_sponsor_consent CHECK(NOT sponsorship_enabled OR (mode IN ('trove','reuse') AND sponsorship_quantity IS NOT NULL AND sponsorship_fingerprint IS NOT NULL AND sponsorship_enabled_at IS NOT NULL));
CREATE INDEX idx_haven_relay_sponsor_need ON app.haven_listing_opportunity(need_id,reuse_listing_id) WHERE mode='reuse' AND sponsorship_enabled;
-- Keep the existing trigger/function identity and all TROVE rules.
CREATE OR REPLACE FUNCTION app.haven_trove_participation_guard() RETURNS trigger LANGUAGE plpgsql SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid;
BEGIN
 IF (NEW.sponsorship_enabled,NEW.sponsorship_quantity,NEW.sponsorship_fingerprint,NEW.sponsorship_enabled_at) IS DISTINCT FROM (OLD.sponsorship_enabled,OLD.sponsorship_quantity,OLD.sponsorship_fingerprint,OLD.sponsorship_enabled_at) THEN
  IF actor IS DISTINCT FROM OLD.seller_user_id OR OLD.mode NOT IN ('trove','reuse') THEN RAISE EXCEPTION 'Seller-owned participation required' USING ERRCODE='42501'; END IF;
  IF NEW.sponsorship_enabled AND (NOT NEW.active OR NEW.eligibility<>'eligible' OR NEW.decision='declined' OR NEW.sponsorship_fingerprint<>NEW.fingerprint OR NEW.evaluated_at<now()-interval '2 minutes'
   OR (NEW.mode='trove' AND NOT EXISTS(SELECT 1 FROM app.product_listing p JOIN app.seller_profile s ON s.id=p.seller_profile_id JOIN app.store st ON st.id=p.store_id AND st.status='active' JOIN app.seller_participation sp ON sp.seller_profile_id=s.id AND sp.mode='trove' AND sp.status='active' WHERE p.id=NEW.product_listing_id AND s.user_id=actor AND p.status='published'))
   OR (NEW.mode='reuse' AND NOT EXISTS(SELECT 1 FROM app.reuse_listing l JOIN app.seller_profile s ON s.id=l.seller_profile_id JOIN app.app_user u ON u.id=s.user_id AND u.status='active' JOIN app.store st ON st.seller_profile_id=s.id AND st.mode='reuse' AND st.status='active' JOIN app.store_shipping_policy shipping ON shipping.store_id=st.id JOIN app.seller_participation sp ON sp.seller_profile_id=s.id AND sp.mode='reuse' AND sp.status='active' WHERE l.id=NEW.reuse_listing_id AND l.owner_user_id IS NULL AND s.user_id=actor AND NEW.evidence->>'disclosure'=jsonb_build_object('condition',l.condition,'description',l.seller_notes,'defects',l.defects)::text AND l.status='active' AND l.availability='available' AND l.quantity>=NEW.sponsorship_quantity AND 'delivery'=ANY(l.handover_methods) AND 'safepay'=ANY(l.payment_methods) AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation r WHERE r.listing_id=l.id AND r.status='active')))
   OR NOT EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=NEW.need_id AND n.status IN ('published','approved','matched','allocated') AND app.haven_public_organization_eligible(n.organization_id))) THEN RAISE EXCEPTION 'Current compatible commercial opportunity required' USING ERRCODE='23514'; END IF;
 END IF;RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_trove_participation_guard() FROM PUBLIC,anon,authenticated,conflumix_app;
CREATE FUNCTION app.haven_public_relay_sponsorships(need uuid) RETURNS TABLE(opportunity_id uuid,listing_id uuid,maximum_quantity integer) LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT o.id,l.id,o.sponsorship_quantity FROM app.haven_listing_opportunity o JOIN app.donation_need n ON n.id=o.need_id JOIN app.reuse_listing l ON l.id=o.reuse_listing_id JOIN app.seller_profile seller ON seller.id=l.seller_profile_id AND seller.user_id=o.seller_user_id JOIN app.app_user u ON u.id=seller.user_id AND u.status='active'
 WHERE o.need_id=need AND o.mode='reuse' AND l.owner_user_id IS NULL AND o.evidence->>'disclosure'=jsonb_build_object('condition',l.condition,'description',l.seller_notes,'defects',l.defects)::text AND o.active AND o.eligibility='eligible' AND o.decision<>'declined' AND o.sponsorship_enabled AND o.sponsorship_fingerprint=o.fingerprint AND o.evaluated_at>now()-interval '2 minutes' AND l.status='active' AND l.availability='available' AND l.quantity>0 AND l.asking_price>0 AND l.currency='PKR'
 AND n.status IN ('published','approved','matched','allocated') AND app.haven_public_organization_eligible(n.organization_id)
 AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation r WHERE r.listing_id=l.id AND r.status='active')
 AND EXISTS(SELECT 1 FROM app.store st JOIN app.store_shipping_policy shipping ON shipping.store_id=st.id JOIN app.seller_participation sp ON sp.seller_profile_id=seller.id AND sp.mode='reuse' AND sp.status='active' WHERE st.seller_profile_id=seller.id AND st.mode='reuse' AND st.status='active' AND 'delivery'=ANY(l.handover_methods) AND 'safepay'=ANY(l.payment_methods))
$$;
REVOKE ALL ON FUNCTION app.haven_public_relay_sponsorships(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_public_relay_sponsorships(uuid) TO conflumix_app;
-- Consent-only recheck permits the same checkout's newly created reservation.
-- Availability is validated separately before the commercial engine locks/reserves stock.
CREATE FUNCTION app.haven_relay_sponsorship_consent(need uuid,listing uuid,opportunity uuid,quantity integer) RETURNS boolean LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT EXISTS(SELECT 1 FROM app.haven_listing_opportunity o JOIN app.reuse_listing l ON l.id=o.reuse_listing_id JOIN app.seller_profile seller ON seller.id=l.seller_profile_id JOIN app.app_user u ON u.id=seller.user_id AND u.status='active' WHERE o.id=opportunity AND o.need_id=need AND l.id=listing AND l.owner_user_id IS NULL AND o.evidence->>'disclosure'=jsonb_build_object('condition',l.condition,'description',l.seller_notes,'defects',l.defects)::text AND o.seller_user_id=seller.user_id AND o.mode='reuse' AND o.active AND o.eligibility='eligible' AND o.decision<>'declined' AND o.sponsorship_enabled AND o.sponsorship_fingerprint=o.fingerprint AND o.evaluated_at>now()-interval '2 minutes' AND o.sponsorship_quantity>=quantity AND quantity>0 AND EXISTS(SELECT 1 FROM app.seller_participation sp JOIN app.store st ON st.seller_profile_id=sp.seller_profile_id AND st.mode='reuse' AND st.status='active' WHERE sp.seller_profile_id=seller.id AND sp.mode='reuse' AND sp.status='active'))
$$;
REVOKE ALL ON FUNCTION app.haven_relay_sponsorship_consent(uuid,uuid,uuid,integer) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_relay_sponsorship_consent(uuid,uuid,uuid,integer) TO conflumix_app;
CREATE OR REPLACE FUNCTION app.haven_trove_sponsorship_guard() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN
 IF NEW.mode='trove' AND (TG_OP='INSERT' OR NEW.participation_opportunity_id IS NOT NULL AND NEW.state='ordered' AND OLD.state='approved') THEN
  IF NOT EXISTS(SELECT 1 FROM app.haven_public_trove_sponsorships(NEW.need_id) x WHERE x.opportunity_id=NEW.participation_opportunity_id AND x.listing_id=NEW.listing_id AND x.maximum_quantity>=NEW.quantity) THEN RAISE EXCEPTION 'Explicit current seller sponsorship consent required' USING ERRCODE='23514'; END IF;
 ELSIF NEW.mode='reuse' AND (TG_OP='INSERT' OR NEW.participation_opportunity_id IS NOT NULL AND NEW.state='ordered' AND OLD.state='approved') THEN
  IF (TG_OP='INSERT' AND NOT EXISTS(SELECT 1 FROM app.haven_public_relay_sponsorships(NEW.need_id) x WHERE x.opportunity_id=NEW.participation_opportunity_id AND x.listing_id=NEW.listing_id AND x.maximum_quantity>=NEW.quantity)) OR (TG_OP='UPDATE' AND NOT app.haven_relay_sponsorship_consent(NEW.need_id,NEW.listing_id,NEW.participation_opportunity_id,NEW.quantity)) THEN RAISE EXCEPTION 'Explicit current professional RELAY consent required' USING ERRCODE='23514'; END IF;
 END IF;RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_trove_sponsorship_guard() FROM PUBLIC,anon,authenticated,conflumix_app;
CREATE FUNCTION app.haven_relay_seller_sponsorships(actor uuid) RETURNS SETOF jsonb LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT jsonb_build_object('id',s.id,'needId',s.need_id,'needTitle',n.title,'organization',org.name,'listingId',l.id,'title',l.title,'quantity',s.quantity,'state',s.state,'orderId',s.reuse_transaction_id,'orderStatus',t.status,'paymentState',t.payment_state,'inspection',i.status,'inspectionOutcome',i.outcome,'createdAt',s.created_at)
 FROM app.haven_sponsorship s JOIN app.reuse_listing l ON l.id=s.listing_id JOIN app.seller_profile seller ON seller.id=l.seller_profile_id JOIN app.donation_need n ON n.id=s.need_id JOIN app.organization org ON org.id=s.organization_id LEFT JOIN app.reuse_transaction t ON t.id=s.reuse_transaction_id LEFT JOIN app.reuse_inspection i ON i.transaction_id=t.id
 WHERE actor=nullif(current_setting('app.haven_actor',true),'')::uuid AND seller.user_id=actor AND l.owner_user_id IS NULL AND s.mode='reuse' ORDER BY s.created_at DESC,s.id LIMIT 1001
$$;
REVOKE ALL ON FUNCTION app.haven_relay_seller_sponsorships(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_relay_seller_sponsorships(uuid) TO conflumix_app;

-- Correct only the HAVEN community allocation branch; preserve TROVE/native/professional behavior.
CREATE OR REPLACE FUNCTION app.haven_allocation_inventory() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE delta numeric;
BEGIN
 IF TG_OP='INSERT' THEN delta=-NEW.quantity;
 ELSIF OLD.status='reserved' AND NEW.status='cancelled' THEN delta=NEW.quantity;
 ELSE RETURN NEW; END IF;
 PERFORM set_config('app.haven_allocation_write',NEW.id::text,true);
 IF NEW.source_mode='haven' THEN
  UPDATE app.donation_resource SET available_quantity=available_quantity+delta,version=version+1,updated_at=now()
   WHERE id=NEW.resource_id AND available_quantity+delta>=0 AND available_quantity+delta<=total_quantity;
 ELSIF NEW.source_mode='trove' AND NEW.variant_id IS NOT NULL THEN
  UPDATE app.listing_variant SET stock_quantity=stock_quantity+delta::integer,updated_at=now() WHERE id=NEW.variant_id AND stock_quantity+delta>=0;
 ELSIF NEW.source_mode='trove' THEN
  UPDATE app.product_listing SET stock_quantity=stock_quantity+delta::integer,version=version+1,updated_at=now() WHERE id=NEW.trove_listing_id AND stock_quantity+delta>=0;
 ELSIF NEW.source_mode='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing WHERE id=NEW.reuse_listing_id AND owner_user_id IS NOT NULL) THEN
  -- Community identity is an indivisible item, not a commercial stock counter.
  UPDATE app.reuse_listing SET status=CASE WHEN delta<0 THEN 'reserved' ELSE 'active' END,version=version+1,updated_at=now()
   WHERE id=NEW.reuse_listing_id AND owner_user_id IS NOT NULL AND quantity=1 AND abs(delta)=1
   AND ((delta<0 AND status='active' AND availability='available') OR (delta>0 AND status='reserved'))
   AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation WHERE listing_id=NEW.reuse_listing_id AND status='active');
 ELSE
  UPDATE app.reuse_listing SET quantity=quantity+delta::integer,
   status=CASE WHEN quantity+delta=0 THEN 'reserved' WHEN status='reserved' AND NOT EXISTS(SELECT 1 FROM app.reuse_reservation WHERE listing_id=NEW.reuse_listing_id AND status='active') THEN 'active' ELSE status END,
   version=version+1,updated_at=now() WHERE id=NEW.reuse_listing_id AND quantity+delta>=0;
 END IF;
 IF NOT FOUND THEN RAISE EXCEPTION 'Source quantity changed; no allocation saved' USING ERRCODE='23514'; END IF;
 PERFORM set_config('app.haven_allocation_write','',true);
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_allocation_inventory() FROM PUBLIC,anon,authenticated,conflumix_app;

REVOKE ALL ON FUNCTION app.haven_allocation_inventory() FROM PUBLIC,anon,authenticated,conflumix_app;
