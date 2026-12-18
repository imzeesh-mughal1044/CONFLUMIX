BEGIN;
ALTER TABLE app.donation_need ADD COLUMN marketplace_requirements jsonb;
ALTER TABLE app.donation_need ADD CONSTRAINT haven_marketplace_requirements_object CHECK (marketplace_requirements IS NULL OR jsonb_typeof(marketplace_requirements)='object' AND octet_length(marketplace_requirements::text)<=40000 AND marketplace_requirements-'trove'-'reuse'='{}'::jsonb);
GRANT UPDATE(marketplace_requirements) ON app.donation_need TO conflumix_app;
CREATE FUNCTION app.haven_requirement_allocation_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 IF NEW.marketplace_requirements IS DISTINCT FROM OLD.marketplace_requirements AND EXISTS(SELECT 1 FROM app.donation_allocation WHERE need_id=OLD.id AND status IN ('reserved','handed_over')) THEN RAISE EXCEPTION 'Resolve existing allocations before changing requirements' USING ERRCODE='23514'; END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_requirement_allocation_guard() FROM PUBLIC,anon,authenticated;
CREATE TRIGGER trg_haven_requirement_allocation_guard BEFORE UPDATE ON app.donation_need FOR EACH ROW EXECUTE FUNCTION app.haven_requirement_allocation_guard();
-- Existing donation_match has a nonnullable donation_resource FK: do not invent donation resources for sale inventory.
CREATE TABLE app.haven_listing_opportunity (
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 need_id uuid NOT NULL REFERENCES app.donation_need(id) ON DELETE RESTRICT,
 mode text NOT NULL CHECK(mode IN ('trove','reuse')),
 product_listing_id uuid REFERENCES app.product_listing(id) ON DELETE RESTRICT,
 reuse_listing_id uuid REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
 seller_user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
 fingerprint text NOT NULL CHECK(length(fingerprint)=64),
 eligibility text NOT NULL CHECK(eligibility IN ('eligible','unconfirmed')),
 active boolean NOT NULL DEFAULT true,
 decision text NOT NULL DEFAULT 'undecided' CHECK(decision IN ('undecided','interested','declined')),
 score numeric(9,6) NOT NULL CHECK(score BETWEEN 0 AND 1),
 available_quantity numeric NOT NULL CHECK(available_quantity>0),
 evidence jsonb NOT NULL CHECK(jsonb_typeof(evidence)='object'),
 evaluated_at timestamptz NOT NULL DEFAULT now(),
 created_at timestamptz NOT NULL DEFAULT now(),
 CHECK(mode='trove' AND product_listing_id IS NOT NULL AND reuse_listing_id IS NULL OR mode='reuse' AND reuse_listing_id IS NOT NULL AND product_listing_id IS NULL)
);
CREATE UNIQUE INDEX haven_opportunity_trove_unique ON app.haven_listing_opportunity(need_id,product_listing_id) WHERE mode='trove';
CREATE UNIQUE INDEX haven_opportunity_reuse_unique ON app.haven_listing_opportunity(need_id,reuse_listing_id) WHERE mode='reuse';
CREATE INDEX haven_opportunity_seller_active ON app.haven_listing_opportunity(seller_user_id,score DESC,id) WHERE active;
CREATE INDEX haven_opportunity_need_active ON app.haven_listing_opportunity(need_id,score DESC,id) WHERE active;
ALTER TABLE app.haven_listing_opportunity ENABLE ROW LEVEL SECURITY;
REVOKE ALL ON app.haven_listing_opportunity FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT,INSERT,UPDATE ON app.haven_listing_opportunity TO conflumix_app;
CREATE POLICY haven_opportunity_read ON app.haven_listing_opportunity FOR SELECT TO conflumix_app USING (
 current_setting('app.haven_matching',true)='on' OR seller_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid OR
 EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need_id AND n.requester_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid));
CREATE POLICY haven_opportunity_insert ON app.haven_listing_opportunity FOR INSERT TO conflumix_app WITH CHECK(current_setting('app.haven_matching',true)='on');
CREATE POLICY haven_opportunity_update ON app.haven_listing_opportunity FOR UPDATE TO conflumix_app USING(current_setting('app.haven_matching',true)='on') WITH CHECK(current_setting('app.haven_matching',true)='on');
INSERT INTO ref.notification_type(code,label,default_in_app,default_email) VALUES('haven_listing_match','HAVEN listing opportunity',true,false) ON CONFLICT(code) DO NOTHING;
COMMENT ON TABLE app.haven_listing_opportunity IS 'BE-DON-06 potential sale-listing compatibility only; never pledge, reservation, donation or completed fulfilment.';
COMMIT;
