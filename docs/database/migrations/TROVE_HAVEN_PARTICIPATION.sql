-- TROVE seller sponsorship consent lives on the existing deterministic opportunity.
ALTER TABLE app.haven_listing_opportunity
 ADD COLUMN sponsorship_enabled boolean NOT NULL DEFAULT false,
 ADD COLUMN sponsorship_quantity integer CHECK(sponsorship_quantity BETWEEN 1 AND 100),
 ADD COLUMN sponsorship_fingerprint text CHECK(sponsorship_fingerprint IS NULL OR length(sponsorship_fingerprint)=64),
 ADD COLUMN sponsorship_enabled_at timestamptz;
ALTER TABLE app.haven_listing_opportunity ADD CONSTRAINT ck_haven_sponsor_consent CHECK(NOT sponsorship_enabled OR (mode='trove' AND sponsorship_quantity IS NOT NULL AND sponsorship_fingerprint IS NOT NULL AND sponsorship_enabled_at IS NOT NULL));
CREATE INDEX idx_haven_trove_sponsor_need ON app.haven_listing_opportunity(need_id,product_listing_id) WHERE mode='trove' AND sponsorship_enabled;
CREATE FUNCTION app.haven_trove_participation_guard() RETURNS trigger LANGUAGE plpgsql SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid;
BEGIN
 IF (NEW.sponsorship_enabled,NEW.sponsorship_quantity,NEW.sponsorship_fingerprint,NEW.sponsorship_enabled_at) IS DISTINCT FROM
    (OLD.sponsorship_enabled,OLD.sponsorship_quantity,OLD.sponsorship_fingerprint,OLD.sponsorship_enabled_at) THEN
  IF actor IS DISTINCT FROM OLD.seller_user_id OR OLD.mode<>'trove' THEN RAISE EXCEPTION 'Seller-owned TROVE participation required' USING ERRCODE='42501'; END IF;
  IF NEW.sponsorship_enabled AND (NOT NEW.active OR NEW.eligibility<>'eligible' OR NEW.decision='declined' OR NEW.sponsorship_fingerprint<>NEW.fingerprint OR NEW.evaluated_at<now()-interval '2 minutes'
    OR NOT EXISTS(SELECT 1 FROM app.product_listing p JOIN app.seller_profile s ON s.id=p.seller_profile_id JOIN app.store st ON st.id=p.store_id AND st.status='active' JOIN app.seller_participation sp ON sp.seller_profile_id=s.id AND sp.mode='trove' AND sp.status='active' WHERE p.id=NEW.product_listing_id AND s.user_id=actor AND p.status='published')
    OR NOT EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=NEW.need_id AND n.status IN ('published','approved','matched','allocated') AND app.haven_public_organization_eligible(n.organization_id)))
   THEN RAISE EXCEPTION 'Current compatible TROVE opportunity required' USING ERRCODE='23514'; END IF;
 END IF;RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_trove_participation_guard() FROM PUBLIC,anon,authenticated,conflumix_app;
CREATE TRIGGER trg_haven_trove_participation BEFORE UPDATE ON app.haven_listing_opportunity FOR EACH ROW EXECUTE FUNCTION app.haven_trove_participation_guard();
-- Minimal public projection; private opportunity evidence, decisions and owner IDs are not exposed.
CREATE FUNCTION app.haven_public_trove_sponsorships(need uuid) RETURNS TABLE(opportunity_id uuid,listing_id uuid,maximum_quantity integer) LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT o.id,o.product_listing_id,o.sponsorship_quantity FROM app.haven_listing_opportunity o JOIN app.donation_need n ON n.id=o.need_id JOIN app.product_listing p ON p.id=o.product_listing_id JOIN app.app_user u ON u.id=o.seller_user_id AND u.status='active'
 WHERE o.need_id=need AND o.mode='trove' AND o.active AND o.eligibility='eligible' AND o.decision<>'declined' AND o.sponsorship_enabled AND o.sponsorship_fingerprint=o.fingerprint AND o.evaluated_at>now()-interval '2 minutes' AND p.status='published' AND n.status IN ('published','approved','matched','allocated') AND app.haven_public_organization_eligible(n.organization_id)
$$;
REVOKE ALL ON FUNCTION app.haven_public_trove_sponsorships(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_public_trove_sponsorships(uuid) TO conflumix_app;
ALTER TABLE app.haven_sponsorship ADD COLUMN participation_opportunity_id uuid REFERENCES app.haven_listing_opportunity(id) ON DELETE RESTRICT;
GRANT INSERT(participation_opportunity_id) ON app.haven_sponsorship TO conflumix_app;
CREATE FUNCTION app.haven_trove_sponsorship_guard() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN
 IF NEW.mode='trove' AND (TG_OP='INSERT' OR NEW.participation_opportunity_id IS NOT NULL AND NEW.state='ordered' AND OLD.state='approved') THEN
  IF NOT EXISTS(SELECT 1 FROM app.haven_public_trove_sponsorships(NEW.need_id) x WHERE x.opportunity_id=NEW.participation_opportunity_id AND x.listing_id=NEW.listing_id AND x.maximum_quantity>=NEW.quantity) THEN RAISE EXCEPTION 'Explicit current seller sponsorship consent required' USING ERRCODE='23514'; END IF;
 END IF;RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_trove_sponsorship_guard() FROM PUBLIC,anon,authenticated,conflumix_app;
CREATE TRIGGER trg_haven_trove_sponsorship BEFORE INSERT OR UPDATE ON app.haven_sponsorship FOR EACH ROW EXECUTE FUNCTION app.haven_trove_sponsorship_guard();
-- Sellers see their own sponsored sales without receiving sponsor or beneficiary private addresses.
CREATE FUNCTION app.haven_trove_seller_sponsorships(actor uuid) RETURNS SETOF jsonb LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT jsonb_build_object('id',s.id,'needId',s.need_id,'needTitle',n.title,'organization',org.name,'listingId',p.id,'title',p.title,'quantity',s.quantity,'state',s.state,'orderId',s.order_id,'orderStatus',o.status,'paymentState',o.payment_state,'createdAt',s.created_at)
 FROM app.haven_sponsorship s JOIN app.product_listing p ON p.id=s.listing_id JOIN app.seller_profile seller ON seller.id=p.seller_profile_id JOIN app.donation_need n ON n.id=s.need_id JOIN app.organization org ON org.id=s.organization_id LEFT JOIN app.sales_order o ON o.id=s.order_id
 WHERE actor=nullif(current_setting('app.haven_actor',true),'')::uuid AND seller.user_id=actor AND s.mode='trove' ORDER BY s.created_at DESC,s.id LIMIT 1001
$$;
REVOKE ALL ON FUNCTION app.haven_trove_seller_sponsorships(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_trove_seller_sponsorships(uuid) TO conflumix_app;
