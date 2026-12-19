-- Pending additive migration. Apply once through the approved Supabase MCP workflow.
-- No browser grants, role membership, default privileges or Storage policies are changed.
BEGIN;

CREATE TABLE app.haven_contribution_rate (
 mechanism text PRIMARY KEY CHECK(mechanism IN ('trove_seller','reuse_seller','forge_publisher','forge_solver')),
 policy_version text NOT NULL, minimum_percent numeric(5,2) NOT NULL,
 recommended_percent numeric(5,2) NOT NULL, maximum_percent numeric(5,2) NOT NULL,
 CHECK(0<minimum_percent AND minimum_percent<=recommended_percent AND recommended_percent<=maximum_percent AND maximum_percent<=100)
);
-- Single authoritative set of approved rates; API/frontend controls read these rows.
INSERT INTO app.haven_contribution_rate VALUES
 ('trove_seller','2026-12-19',1,2,3),('reuse_seller','2026-12-19',.5,1,2),
 ('forge_publisher','2026-12-19',1,4,5),('forge_solver','2026-12-19',1,3,5);
REVOKE ALL ON app.haven_contribution_rate FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT ON app.haven_contribution_rate TO conflumix_app;

ALTER TABLE app.donation_claim ALTER COLUMN resource_id DROP NOT NULL;
ALTER TABLE app.donation_claim
 ADD COLUMN direction text NOT NULL DEFAULT 'resource_claim' CHECK(direction IN ('resource_claim','donor_offer')),
 ADD COLUMN need_id uuid REFERENCES app.donation_need(id) ON DELETE RESTRICT,
 ADD COLUMN source_mode text NOT NULL DEFAULT 'haven' CHECK(source_mode IN ('haven','trove','reuse')),
 ADD COLUMN source_owner_user_id uuid REFERENCES app.app_user(id) ON DELETE RESTRICT,
 ADD COLUMN trove_listing_id uuid REFERENCES app.product_listing(id) ON DELETE RESTRICT,
 ADD COLUMN variant_id uuid REFERENCES app.listing_variant(id) ON DELETE RESTRICT,
 ADD COLUMN reuse_listing_id uuid REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
 ADD COLUMN created_by_user_id uuid REFERENCES app.app_user(id) ON DELETE RESTRICT,
 ADD COLUMN approved_quantity numeric(12,3),
 ADD COLUMN review_outcome text CHECK(review_outcome IN ('approved','rejected')),
 ADD COLUMN category_id uuid REFERENCES ref.category(id) ON DELETE RESTRICT,
 ADD COLUMN unit text,
 ADD COLUMN client_request_id uuid,
 ADD COLUMN consent_digest text,
 ADD COLUMN consent_snapshot jsonb,
 ADD COLUMN source_snapshot jsonb;
ALTER TABLE app.donation_claim ADD CONSTRAINT ck_haven_claim_source CHECK(
 (source_mode='haven' AND resource_id IS NOT NULL AND trove_listing_id IS NULL AND reuse_listing_id IS NULL AND variant_id IS NULL) OR
 (source_mode='trove' AND resource_id IS NULL AND trove_listing_id IS NOT NULL AND reuse_listing_id IS NULL) OR
 (source_mode='reuse' AND resource_id IS NULL AND trove_listing_id IS NULL AND reuse_listing_id IS NOT NULL AND variant_id IS NULL));
ALTER TABLE app.donation_claim ADD CONSTRAINT ck_haven_claim_approval CHECK(
 approved_quantity IS NULL OR approved_quantity>0 AND approved_quantity<=requested_quantity);
CREATE UNIQUE INDEX uq_haven_claim_request ON app.donation_claim(created_by_user_id,client_request_id) WHERE client_request_id IS NOT NULL;
CREATE UNIQUE INDEX uq_haven_claim_live_request ON app.donation_claim(organization_id,need_id,resource_id)
 WHERE direction='resource_claim' AND status IN ('pending','approved') AND need_id IS NOT NULL;
CREATE INDEX idx_haven_claim_source_owner ON app.donation_claim(source_owner_user_id,created_at DESC,id DESC);
CREATE INDEX idx_haven_claim_organization ON app.donation_claim(organization_id,created_at DESC,id DESC);
CREATE INDEX idx_haven_claim_need ON app.donation_claim(need_id,status);

ALTER TABLE app.donation_allocation ALTER COLUMN resource_id DROP NOT NULL;
ALTER TABLE app.donation_allocation
 ADD COLUMN source_mode text,
 ADD COLUMN trove_listing_id uuid REFERENCES app.product_listing(id) ON DELETE RESTRICT,
 ADD COLUMN variant_id uuid REFERENCES app.listing_variant(id) ON DELETE RESTRICT,
 ADD COLUMN reuse_listing_id uuid REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
 ADD COLUMN released_at timestamptz;
CREATE UNIQUE INDEX uq_haven_allocation_claim ON app.donation_allocation(claim_id);

ALTER TABLE app.donation_claim ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.donation_claim_event ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.donation_allocation ENABLE ROW LEVEL SECURITY;
CREATE POLICY haven_claim_participants ON app.donation_claim TO conflumix_app
 USING(claimant_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid OR
 source_owner_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid OR
 created_by_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid OR
 EXISTS(SELECT 1 FROM app.donation_resource r WHERE r.id=resource_id AND r.donor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid))
 WITH CHECK(claimant_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid OR source_owner_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid);
CREATE POLICY haven_claim_events_participants ON app.donation_claim_event TO conflumix_app
 USING(EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.id=claim_id))
 WITH CHECK(pg_trigger_depth()>0 AND EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.id=claim_id));
CREATE POLICY haven_allocation_participants ON app.donation_allocation TO conflumix_app
 USING(EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.id=claim_id))
 WITH CHECK(EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.id=claim_id));
REVOKE ALL ON app.donation_claim,app.donation_claim_event,app.donation_allocation FROM PUBLIC,anon,authenticated,conflumix_analytics;
REVOKE DELETE,UPDATE ON app.donation_claim,app.donation_claim_event,app.donation_allocation FROM conflumix_app;
GRANT UPDATE(status,approved_quantity,review_outcome,decided_by,decision_reason,decided_at,version,updated_at) ON app.donation_claim TO conflumix_app;
GRANT UPDATE(status,released_at) ON app.donation_allocation TO conflumix_app;

CREATE FUNCTION app.haven_claim_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid; recipient uuid; source_owner uuid;
BEGIN
 IF TG_OP='INSERT' THEN
  IF NEW.need_id IS NULL OR NEW.client_request_id IS NULL OR NEW.consent_digest IS NULL OR NEW.consent_snapshot IS NULL
   OR NEW.source_snapshot IS NULL OR NEW.source_owner_user_id IS NULL OR NEW.created_by_user_id IS DISTINCT FROM actor
   OR NEW.status<>'pending' OR NEW.approved_quantity IS NOT NULL OR NEW.review_outcome IS NOT NULL OR NEW.version<>1
   THEN RAISE EXCEPTION 'Explicit valid contribution confirmation required' USING ERRCODE='23514'; END IF;
  SELECT o.created_by INTO recipient FROM app.donation_need n JOIN app.organization o ON o.id=n.organization_id
   WHERE n.id=NEW.need_id AND n.organization_id=NEW.organization_id AND n.status IN ('published','approved','matched','allocated')
    AND n.published_at IS NOT NULL AND app.haven_public_organization_eligible(o.id) AND n.category_id=NEW.category_id AND n.unit=NEW.unit;
  IF recipient IS NULL OR recipient<>NEW.claimant_user_id OR NEW.source_owner_user_id=recipient
   OR NEW.direction='resource_claim' AND actor<>recipient OR NEW.direction='donor_offer' AND actor<>NEW.source_owner_user_id
   THEN RAISE EXCEPTION 'Contribution participants or need are ineligible' USING ERRCODE='23514'; END IF;
  IF NEW.source_mode='haven' THEN
   SELECT donor_user_id INTO source_owner FROM app.donation_resource WHERE id=NEW.resource_id AND status='active' AND published_at IS NOT NULL AND available_quantity>0;
  ELSIF NEW.source_mode='trove' THEN
   SELECT s.user_id INTO source_owner FROM app.product_listing p JOIN app.seller_profile s ON s.id=p.seller_profile_id
    WHERE p.id=NEW.trove_listing_id AND p.status='published' AND p.published_at IS NOT NULL;
   IF NEW.variant_id IS NOT NULL AND NOT EXISTS(SELECT 1 FROM app.listing_variant WHERE id=NEW.variant_id AND listing_id=NEW.trove_listing_id AND is_active)
    THEN RAISE EXCEPTION 'Variant does not belong to source' USING ERRCODE='23514'; END IF;
  ELSE
   SELECT coalesce(l.owner_user_id,s.user_id) INTO source_owner FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id
    WHERE l.id=NEW.reuse_listing_id AND l.status='active' AND l.availability='available' AND l.published_at IS NOT NULL;
  END IF;
  IF source_owner IS NULL OR source_owner IS DISTINCT FROM NEW.source_owner_user_id
   OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=source_owner AND status='active')
   THEN RAISE EXCEPTION 'Source ownership unavailable' USING ERRCODE='23514'; END IF;
 ELSE
  -- Historical rows lack the new explicit-consent/source contract. Preserve them
  -- read-only until a separately validated compatibility workflow is available.
  IF OLD.created_by_user_id IS NULL OR OLD.source_owner_user_id IS NULL OR OLD.need_id IS NULL
   OR OLD.consent_digest IS NULL OR actor IS NULL
   THEN RAISE EXCEPTION 'Legacy claim requires validated compatibility handling' USING ERRCODE='23514'; END IF;
  IF NEW.version<>OLD.version+1 OR OLD.status NOT IN ('pending','approved')
   OR OLD.status='approved' AND NEW.status<>'cancelled'
   OR OLD.status='pending' AND NEW.status NOT IN ('approved','rejected','withdrawn','cancelled')
   THEN RAISE EXCEPTION 'Invalid claim transition/version' USING ERRCODE='23514'; END IF;
  IF NEW.status IN ('approved','rejected') AND actor<>(CASE WHEN OLD.direction='resource_claim' THEN OLD.source_owner_user_id ELSE OLD.claimant_user_id END)
   THEN RAISE EXCEPTION 'Claim review is not authorized' USING ERRCODE='42501'; END IF;
  IF NEW.status='withdrawn' AND actor<>OLD.created_by_user_id THEN RAISE EXCEPTION 'Withdrawal not authorized' USING ERRCODE='42501'; END IF;
  IF NEW.status='cancelled' AND actor NOT IN (OLD.source_owner_user_id,OLD.claimant_user_id,OLD.created_by_user_id) THEN RAISE EXCEPTION 'Cancellation not authorized' USING ERRCODE='42501'; END IF;
  IF NEW.status IN ('approved','rejected') AND (NEW.decided_by IS DISTINCT FROM actor OR NEW.decided_at IS NULL OR NEW.review_outcome IS DISTINCT FROM NEW.status)
   THEN RAISE EXCEPTION 'Review evidence required' USING ERRCODE='23514'; END IF;
  IF NEW.status='approved' AND NEW.approved_quantity IS NULL THEN RAISE EXCEPTION 'Approved quantity required' USING ERRCODE='23514'; END IF;
  IF OLD.status='approved' AND (NEW.approved_quantity,NEW.review_outcome,NEW.decided_by,NEW.decided_at) IS DISTINCT FROM (OLD.approved_quantity,OLD.review_outcome,OLD.decided_by,OLD.decided_at)
   THEN RAISE EXCEPTION 'Historical decision is immutable' USING ERRCODE='23514'; END IF;
 END IF;
 IF NOT EXISTS(SELECT 1 FROM app.app_user u WHERE u.id=actor AND u.status='active') THEN RAISE EXCEPTION 'Inactive participant' USING ERRCODE='42501'; END IF;
 RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_claim_guard BEFORE INSERT OR UPDATE ON app.donation_claim FOR EACH ROW EXECUTE FUNCTION app.haven_claim_guard();
CREATE FUNCTION app.haven_claim_history() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 INSERT INTO app.donation_claim_event(claim_id,from_status,to_status,actor_user_id,detail)
 VALUES(NEW.id,CASE WHEN TG_OP='INSERT' THEN NULL ELSE OLD.status END,NEW.status,nullif(current_setting('app.haven_actor',true),'')::uuid,NEW.decision_reason);
 RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_claim_history AFTER INSERT OR UPDATE ON app.donation_claim FOR EACH ROW EXECUTE FUNCTION app.haven_claim_history();
REVOKE ALL ON FUNCTION app.haven_claim_guard(),app.haven_claim_history() FROM PUBLIC,anon,authenticated;

-- Monetary intents are real HAVEN subjects, never dummy merchandise orders.
CREATE TABLE app.haven_financial_contribution (
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(), contributor_user_id uuid NOT NULL REFERENCES app.app_user(id),
 recipient_user_id uuid NOT NULL REFERENCES app.app_user(id),organization_id uuid NOT NULL REFERENCES app.organization(id),
 need_id uuid NOT NULL REFERENCES app.donation_need(id),
 mechanism text NOT NULL CHECK(mechanism IN ('direct_money','trove_seller','reuse_seller','forge_publisher','forge_solver')),
 source_id uuid, policy_version text, basis_minor bigint, percentage numeric(5,2),
 basis_definition text NOT NULL, amount_minor bigint NOT NULL CHECK(amount_minor>0),currency char(3) NOT NULL DEFAULT 'PKR' CHECK(currency='PKR'),
 state text NOT NULL DEFAULT 'intent' CHECK(state IN ('intent','pending_payment','sandbox_confirmed','payment_failed','cancelled','reconciliation_required')),
 consent_digest text NOT NULL,consent_snapshot jsonb NOT NULL,client_request_id uuid NOT NULL,
 created_at timestamptz NOT NULL DEFAULT now(),updated_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(contributor_user_id,client_request_id),UNIQUE(id,contributor_user_id,amount_minor,currency),
 CHECK(mechanism='direct_money' AND source_id IS NULL AND percentage IS NULL AND basis_minor IS NULL OR mechanism<>'direct_money' AND source_id IS NOT NULL AND percentage>0 AND basis_minor>0)
);
CREATE INDEX idx_haven_finance_recipient ON app.haven_financial_contribution(recipient_user_id,created_at DESC,id DESC);
CREATE INDEX idx_haven_finance_need ON app.haven_financial_contribution(need_id,state);
ALTER TABLE app.haven_financial_contribution ENABLE ROW LEVEL SECURITY;
CREATE POLICY haven_financial_participants ON app.haven_financial_contribution TO conflumix_app
 USING(contributor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid OR recipient_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid)
 WITH CHECK(contributor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid);
REVOKE ALL ON app.haven_financial_contribution FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT,INSERT ON app.haven_financial_contribution TO conflumix_app;
GRANT UPDATE(state,updated_at) ON app.haven_financial_contribution TO conflumix_app;

CREATE FUNCTION app.haven_contribution_basis(mechanism text,source uuid,actor uuid) RETURNS bigint
 LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE amount numeric;
BEGIN
 IF actor IS DISTINCT FROM nullif(current_setting('app.haven_actor',true),'')::uuid THEN RETURN NULL; END IF;
 IF mechanism='trove_seller' THEN
  SELECT (o.subtotal-o.discount_total)*100 INTO amount FROM app.sales_order o JOIN app.seller_profile s ON s.id=o.seller_profile_id
   WHERE o.id=source AND s.user_id=actor AND o.status='completed' AND o.currency='PKR'
    AND o.payment_state IN ('sandbox_confirmed','offline_recorded') AND o.inventory_restored_at IS NULL
    AND NOT EXISTS(SELECT 1 FROM app.return_request rr WHERE rr.order_id=o.id AND rr.status<>'rejected')
    AND NOT EXISTS(SELECT 1 FROM app.trove_refund_resolution rf WHERE rf.order_id=o.id);
 ELSIF mechanism='reuse_seller' THEN
  SELECT t.agreed_price*t.quantity*100 INTO amount FROM app.reuse_transaction t JOIN app.reuse_listing l ON l.id=t.listing_id
   WHERE t.id=source AND t.seller_user_id=actor AND l.owner_user_id IS NULL AND t.status='completed' AND t.currency='PKR'
    AND t.payment_state IN ('sandbox_confirmed','offline_recorded') AND t.inventory_restored_at IS NULL
    AND NOT EXISTS(SELECT 1 FROM app.return_request rr WHERE rr.reuse_transaction_id=t.id AND rr.status<>'rejected')
    AND NOT EXISTS(SELECT 1 FROM app.reuse_refund_resolution rf WHERE rf.transaction_id=t.id);
 ELSIF mechanism IN ('forge_publisher','forge_solver') THEN
  SELECT a.agreed_compensation*100 INTO amount FROM app.task_assignment a JOIN app.task t ON t.id=a.task_id
   WHERE a.id=source AND a.status='completed' AND t.status='completed' AND a.currency='PKR'
    AND (mechanism='forge_publisher' AND a.owner_user_id=actor OR mechanism='forge_solver' AND a.solver_user_id=actor)
    AND EXISTS(SELECT 1 FROM app.task_completion c WHERE c.assignment_id=a.id AND c.outcome='completed' AND c.confirmed_by=a.owner_user_id);
 END IF;
 IF amount IS NULL OR amount<=0 OR amount<>trunc(amount) OR amount>99999999999 THEN RETURN NULL; END IF;
 RETURN amount::bigint;
END $$;
REVOKE ALL ON FUNCTION app.haven_contribution_basis(text,uuid,uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_contribution_basis(text,uuid,uuid) TO conflumix_app;

CREATE FUNCTION app.haven_financial_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid; recipient uuid; policy app.haven_contribution_rate%ROWTYPE; basis bigint;
BEGIN
 IF TG_OP='INSERT' THEN
  IF actor IS NULL OR NEW.contributor_user_id IS DISTINCT FROM actor OR NEW.state<>'intent'
   OR length(NEW.consent_digest)<>64 OR jsonb_typeof(NEW.consent_snapshot)<>'object'
   OR NEW.client_request_id='00000000-0000-0000-0000-000000000000'
   OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=actor AND status='active')
   THEN RAISE EXCEPTION 'Explicit active contributor required' USING ERRCODE='42501'; END IF;
  SELECT o.created_by INTO recipient FROM app.donation_need n JOIN app.organization o ON o.id=n.organization_id
   WHERE n.id=NEW.need_id AND n.organization_id=NEW.organization_id AND n.published_at IS NOT NULL
    AND n.status IN ('published','approved','matched','allocated') AND app.haven_public_organization_eligible(o.id);
  IF recipient IS NULL OR recipient IS DISTINCT FROM NEW.recipient_user_id OR recipient=actor
   THEN RAISE EXCEPTION 'Ineligible contribution recipient' USING ERRCODE='23514'; END IF;
  IF NEW.mechanism='direct_money' THEN
   IF NEW.source_id IS NOT NULL OR NEW.percentage IS NOT NULL OR NEW.basis_minor IS NOT NULL OR NEW.policy_version IS NOT NULL
    THEN RAISE EXCEPTION 'Direct money has no percentage basis' USING ERRCODE='23514'; END IF;
  ELSE
   SELECT * INTO policy FROM app.haven_contribution_rate WHERE mechanism=NEW.mechanism;
   basis=app.haven_contribution_basis(NEW.mechanism,NEW.source_id,actor);
   IF basis IS NULL OR policy.mechanism IS NULL OR NEW.percentage IS NULL OR NEW.basis_minor IS DISTINCT FROM basis
    OR NEW.percentage<policy.minimum_percent OR NEW.percentage>policy.maximum_percent OR NEW.policy_version IS DISTINCT FROM policy.policy_version
    OR NEW.amount_minor<>round(basis*NEW.percentage/100)
    THEN RAISE EXCEPTION 'Contribution basis or percentage changed' USING ERRCODE='23514'; END IF;
  END IF;
 ELSE
  IF (to_jsonb(NEW)-ARRAY['state','updated_at']) IS DISTINCT FROM (to_jsonb(OLD)-ARRAY['state','updated_at'])
   OR OLD.state IN ('sandbox_confirmed','cancelled')
   THEN RAISE EXCEPTION 'Immutable financial intent' USING ERRCODE='23514'; END IF;
  IF NOT (OLD.state='intent' AND NEW.state='cancelled' AND actor=OLD.contributor_user_id) AND NOT (
   pg_trigger_depth()>1 AND EXISTS(SELECT 1 FROM app.payment p WHERE p.haven_contribution_id=OLD.id
    AND p.mode='haven' AND p.subject_type='haven_contribution' AND p.subject_id=OLD.id
    AND p.payer_user_id=OLD.contributor_user_id AND p.amount_minor=OLD.amount_minor AND p.currency=OLD.currency
    AND NEW.state=CASE p.state WHEN 'pending_sandbox' THEN 'pending_payment' WHEN 'sandbox_confirmed' THEN 'sandbox_confirmed'
      WHEN 'reconciliation_required' THEN 'reconciliation_required' ELSE 'payment_failed' END))
   THEN RAISE EXCEPTION 'Authoritative payment transition required' USING ERRCODE='23514'; END IF;
 END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_financial_guard() FROM PUBLIC,anon,authenticated;
CREATE TRIGGER trg_haven_financial_guard BEFORE INSERT OR UPDATE ON app.haven_financial_contribution FOR EACH ROW EXECUTE FUNCTION app.haven_financial_guard();

ALTER TABLE app.payment ADD COLUMN haven_contribution_id uuid REFERENCES app.haven_financial_contribution(id) ON DELETE RESTRICT;
ALTER TABLE app.payment_attempt ADD COLUMN haven_contribution_id uuid REFERENCES app.haven_financial_contribution(id) ON DELETE RESTRICT;
ALTER TABLE app.payment DROP CONSTRAINT ck_payment_current_scope;
ALTER TABLE app.payment ADD CONSTRAINT ck_payment_current_scope CHECK(
 (mode='trove' AND subject_type='trove_order' AND forge_assignment_id IS NULL AND haven_contribution_id IS NULL) OR
 (mode='reuse' AND subject_type='reuse_transaction' AND forge_assignment_id IS NULL AND haven_contribution_id IS NULL) OR
 (mode='forge' AND subject_type='task_assignment' AND forge_assignment_id IS NOT NULL AND subject_id=forge_assignment_id AND method='safepay_sandbox' AND haven_contribution_id IS NULL) OR
 (mode='haven' AND subject_type='haven_contribution' AND forge_assignment_id IS NULL AND haven_contribution_id IS NOT NULL AND subject_id=haven_contribution_id AND method='safepay_sandbox'));
ALTER TABLE app.payment ADD CONSTRAINT fk_haven_payment_snapshot FOREIGN KEY(haven_contribution_id,payer_user_id,amount_minor,currency)
 REFERENCES app.haven_financial_contribution(id,contributor_user_id,amount_minor,currency) ON DELETE RESTRICT;
ALTER TABLE app.payment ADD CONSTRAINT uq_payment_haven_snapshot UNIQUE(id,haven_contribution_id,amount_minor,currency);
ALTER TABLE app.payment_attempt DROP CONSTRAINT ck_payment_attempt_one_order;
ALTER TABLE app.payment_attempt ADD CONSTRAINT ck_payment_attempt_one_order CHECK(num_nonnulls(order_id,reuse_transaction_id,forge_assignment_id,haven_contribution_id)=1);
ALTER TABLE app.payment_attempt ADD CONSTRAINT fk_attempt_haven_snapshot FOREIGN KEY(payment_id,haven_contribution_id,amount_minor,currency)
 REFERENCES app.payment(id,haven_contribution_id,amount_minor,currency) ON DELETE RESTRICT;
CREATE FUNCTION app.haven_payment_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 IF TG_OP='UPDATE' AND OLD.mode='haven' AND
  ((NEW.id,NEW.mode,NEW.subject_type,NEW.subject_id,NEW.haven_contribution_id,NEW.payer_user_id,NEW.method,NEW.amount_minor,NEW.currency)
  IS DISTINCT FROM (OLD.id,OLD.mode,OLD.subject_type,OLD.subject_id,OLD.haven_contribution_id,OLD.payer_user_id,OLD.method,OLD.amount_minor,OLD.currency)
   OR OLD.state='sandbox_confirmed' AND NEW.state<>'sandbox_confirmed')
  THEN RAISE EXCEPTION 'Immutable HAVEN payment identity/confirmation' USING ERRCODE='23514'; END IF;
 IF NEW.mode='haven' AND TG_OP='INSERT' AND (NEW.payer_user_id IS DISTINCT FROM nullif(current_setting('app.haven_actor',true),'')::uuid OR NEW.state<>'pending_sandbox'
  OR NOT EXISTS(SELECT 1 FROM app.haven_financial_contribution f WHERE f.id=NEW.haven_contribution_id AND f.state='intent' AND app.haven_public_organization_eligible(f.organization_id)))
  THEN RAISE EXCEPTION 'Authorized HAVEN intent required' USING ERRCODE='42501'; END IF;
 RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_payment_guard BEFORE INSERT OR UPDATE ON app.payment FOR EACH ROW EXECUTE FUNCTION app.haven_payment_guard();
CREATE FUNCTION app.haven_payment_sync() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN
 IF NEW.mode='haven' AND (TG_OP='INSERT' OR NEW.state IS DISTINCT FROM OLD.state) THEN
  UPDATE app.haven_financial_contribution SET state=CASE NEW.state WHEN 'pending_sandbox' THEN 'pending_payment' WHEN 'sandbox_confirmed' THEN 'sandbox_confirmed'
   WHEN 'reconciliation_required' THEN 'reconciliation_required' ELSE 'payment_failed' END,updated_at=now() WHERE id=NEW.haven_contribution_id;
 END IF; RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_payment_sync AFTER INSERT OR UPDATE ON app.payment FOR EACH ROW EXECUTE FUNCTION app.haven_payment_sync();
REVOKE ALL ON FUNCTION app.haven_payment_guard(),app.haven_payment_sync() FROM PUBLIC,anon,authenticated,conflumix_app;

INSERT INTO ref.notification_type(code,label) VALUES
 ('haven_claim_submitted','HAVEN resource claim submitted'),('haven_offer_submitted','HAVEN donation offered'),
 ('haven_claim_approved','HAVEN claim approved'),('haven_claim_partial','HAVEN claim partially approved'),
 ('haven_claim_rejected','HAVEN request rejected'),('haven_allocation_confirmed','HAVEN allocation confirmed'),
 ('haven_allocation_cancelled','HAVEN allocation cancelled'),('haven_financial_confirmed','HAVEN Sandbox contribution confirmed'),
 ('haven_financial_failed','HAVEN contribution payment requires attention'),('haven_sponsorship_confirmed','HAVEN sponsored purchase confirmed')
 ON CONFLICT(code) DO NOTHING;

-- Allocation is the sole quantity-reservation boundary. Trigger privilege is narrowly
-- scoped to an already authorized, versioned reviewed claim; callers cannot invoke it.
CREATE OR REPLACE FUNCTION app.haven_need_allocation_guard() RETURNS trigger LANGUAGE plpgsql
 SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE c app.donation_claim%ROWTYPE; n app.donation_need%ROWTYPE; actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid;
 available numeric; held numeric; owner_id uuid;
BEGIN
 SELECT * INTO c FROM app.donation_claim WHERE id=NEW.claim_id;
 IF NOT FOUND OR c.created_by_user_id IS NULL OR actor IS NULL OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=actor AND status='active')
  THEN RAISE EXCEPTION 'Authorized current claim required' USING ERRCODE='42501'; END IF;
 IF TG_OP='UPDATE' THEN
  IF (NEW.claim_id,NEW.resource_id,NEW.need_id,NEW.quantity,NEW.source_mode,NEW.trove_listing_id,NEW.variant_id,NEW.reuse_listing_id,NEW.allocated_by,NEW.allocated_at)
   IS DISTINCT FROM (OLD.claim_id,OLD.resource_id,OLD.need_id,OLD.quantity,OLD.source_mode,OLD.trove_listing_id,OLD.variant_id,OLD.reuse_listing_id,OLD.allocated_by,OLD.allocated_at)
   OR OLD.status<>'reserved' OR NEW.status<>'cancelled' OR c.status<>'cancelled'
   OR actor NOT IN (c.source_owner_user_id,c.claimant_user_id,c.created_by_user_id)
   THEN RAISE EXCEPTION 'Invalid allocation release' USING ERRCODE='23514'; END IF;
  NEW.released_at=now(); RETURN NEW;
 END IF;
 IF c.status<>'approved' OR c.approved_quantity IS NULL OR NEW.quantity<>c.approved_quantity OR NEW.status<>'reserved'
  OR actor<>(CASE WHEN c.direction='resource_claim' THEN c.source_owner_user_id ELSE c.claimant_user_id END)
  THEN RAISE EXCEPTION 'Reviewed allocation required' USING ERRCODE='42501'; END IF;
 IF c.source_mode='haven' THEN
  SELECT available_quantity,donor_user_id INTO available,owner_id FROM app.donation_resource WHERE id=c.resource_id
   AND status='active' AND availability IN ('available','limited') AND published_at IS NOT NULL FOR UPDATE;
 ELSIF c.source_mode='trove' THEN
  SELECT p.stock_quantity,s.user_id INTO available,owner_id FROM app.product_listing p JOIN app.seller_profile s ON s.id=p.seller_profile_id
   WHERE p.id=c.trove_listing_id AND p.status='published' AND p.currency='PKR' AND p.published_at IS NOT NULL FOR UPDATE OF p;
  IF c.variant_id IS NOT NULL THEN SELECT stock_quantity INTO available FROM app.listing_variant WHERE id=c.variant_id AND listing_id=c.trove_listing_id AND is_active FOR UPDATE; END IF;
 ELSE
  SELECT l.quantity,coalesce(l.owner_user_id,s.user_id) INTO available,owner_id FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id
   WHERE l.id=c.reuse_listing_id AND l.status='active' AND l.availability='available' AND l.published_at IS NOT NULL FOR UPDATE OF l;
  IF EXISTS(SELECT 1 FROM app.reuse_reservation WHERE listing_id=c.reuse_listing_id AND status='active') THEN available=0; END IF;
 END IF;
 IF available IS NULL OR owner_id<>c.source_owner_user_id OR available<NEW.quantity
  OR c.source_mode<>'haven' AND NEW.quantity<>trunc(NEW.quantity)
  OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=owner_id AND status='active')
  THEN RAISE EXCEPTION 'Source ownership or available quantity changed' USING ERRCODE='23514'; END IF;
 SELECT * INTO n FROM app.donation_need WHERE id=c.need_id FOR UPDATE;
 IF NOT FOUND OR n.organization_id<>c.organization_id OR n.status NOT IN ('published','approved','matched','allocated')
  OR NOT app.haven_public_organization_eligible(n.organization_id) OR n.unit<>c.unit OR n.category_id<>c.category_id
  THEN RAISE EXCEPTION 'Need is not eligible for allocation' USING ERRCODE='23514'; END IF;
 held=app.haven_reserved_need_quantity(n.id);
 IF n.quantity_fulfilled+held+NEW.quantity>n.quantity_required THEN RAISE EXCEPTION 'Need over-allocation' USING ERRCODE='23514'; END IF;
 NEW.resource_id=c.resource_id;NEW.need_id=c.need_id;NEW.source_mode=c.source_mode;
 NEW.trove_listing_id=c.trove_listing_id;NEW.variant_id=c.variant_id;NEW.reuse_listing_id=c.reuse_listing_id;
 NEW.allocated_by=actor;NEW.allocated_at=now();NEW.released_at=NULL;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_need_allocation_guard() FROM PUBLIC,anon,authenticated,conflumix_app;

CREATE FUNCTION app.haven_allocation_inventory() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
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
CREATE TRIGGER trg_haven_allocation_inventory AFTER INSERT OR UPDATE ON app.donation_allocation FOR EACH ROW EXECUTE FUNCTION app.haven_allocation_inventory();

-- Public/owner need quantities must include other participants' holds without
-- exposing claim identities or bypassing claim RLS in general API queries.
CREATE FUNCTION app.haven_reserved_need_quantity(need uuid) RETURNS numeric LANGUAGE sql STABLE
 SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT CASE WHEN EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need AND
  (app.haven_public_organization_eligible(n.organization_id) OR EXISTS(SELECT 1 FROM app.organization o
   WHERE o.id=n.organization_id AND o.created_by=nullif(current_setting('app.haven_actor',true),'')::uuid)))
 THEN (SELECT coalesce(sum(quantity),0) FROM app.donation_allocation WHERE need_id=need AND status='reserved') ELSE 0 END
$$;
REVOKE ALL ON FUNCTION app.haven_reserved_need_quantity(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_reserved_need_quantity(uuid) TO conflumix_app;

CREATE OR REPLACE FUNCTION app.haven_resource_guard() RETURNS trigger LANGUAGE plpgsql
 SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE allocation app.donation_allocation%ROWTYPE; delta numeric;
BEGIN
 IF TG_OP='UPDATE' AND pg_trigger_depth()>1 AND nullif(current_setting('app.haven_allocation_write',true),'') IS NOT NULL THEN
  SELECT * INTO allocation FROM app.donation_allocation WHERE id=nullif(current_setting('app.haven_allocation_write',true),'')::uuid
   AND resource_id=OLD.id AND source_mode='haven';
  IF NOT FOUND THEN RAISE EXCEPTION 'Allocation context is invalid' USING ERRCODE='23514'; END IF;
  delta=CASE WHEN allocation.status='reserved' THEN -allocation.quantity WHEN allocation.status='cancelled' AND allocation.released_at IS NOT NULL THEN allocation.quantity ELSE NULL END;
  IF delta IS NULL OR NEW.available_quantity<>OLD.available_quantity+delta OR NEW.available_quantity<0 OR NEW.available_quantity>OLD.total_quantity
   OR NEW.version<>OLD.version+1 OR (to_jsonb(NEW)-ARRAY['available_quantity','version','updated_at']) IS DISTINCT FROM (to_jsonb(OLD)-ARRAY['available_quantity','version','updated_at'])
   THEN RAISE EXCEPTION 'Allocation cannot change resource semantics' USING ERRCODE='23514'; END IF;
  RETURN NEW;
 END IF;
 IF TG_OP='INSERT' THEN
  IF NEW.client_request_id IS NULL OR NEW.version<>1 OR NEW.status NOT IN ('draft','active') OR NEW.available_quantity<>NEW.total_quantity OR NEW.donor_type<>'individual' OR NEW.item_id IS NOT NULL OR NEW.donor_organization_id IS NOT NULL THEN RAISE EXCEPTION 'Invalid initial resource state' USING ERRCODE='23514'; END IF;
 ELSE
  IF NEW.version<>OLD.version+1 OR OLD.status NOT IN ('draft','active') OR NEW.status NOT IN ('draft','active','archived') OR OLD.status='active' AND NEW.status='draft' THEN RAISE EXCEPTION 'Invalid resource transition/version' USING ERRCODE='23514'; END IF;
  IF OLD.total_quantity<>OLD.available_quantity OR EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.resource_id=OLD.id AND c.status IN ('pending','approved','completed')) OR EXISTS(SELECT 1 FROM app.donation_allocation a WHERE a.resource_id=OLD.id AND a.status IN ('reserved','handed_over')) THEN
   RAISE EXCEPTION 'Resource has linked commitments' USING ERRCODE='23514';
  END IF;
 END IF;
 IF NEW.status='active' AND (length(btrim(NEW.title))<5 OR length(btrim(NEW.description))<20 OR NEW.locality_id IS NULL OR length(btrim(coalesce(NEW.handover_method,'')))<3 OR NEW.available_quantity<=0) THEN RAISE EXCEPTION 'Publication information incomplete' USING ERRCODE='23514'; END IF;
 IF NEW.status='active' THEN NEW.published_at=coalesce(NEW.published_at,now()); END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_resource_guard() FROM PUBLIC,anon,authenticated;

-- History writes execute only as nested trusted triggers and identify the actual
-- reviewer; donors retain their own resource history, including allocation events.
CREATE OR REPLACE FUNCTION app.haven_resource_history() RETURNS trigger LANGUAGE plpgsql
 SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN
 IF pg_trigger_depth()<1 THEN RAISE EXCEPTION 'Trigger-only resource history' USING ERRCODE='42501'; END IF;
 INSERT INTO app.haven_resource_event(resource_id,actor_user_id,version,event_type,from_status,to_status,snapshot)
 VALUES(NEW.id,nullif(current_setting('app.haven_actor',true),'')::uuid,NEW.version,
 CASE WHEN TG_OP='INSERT' THEN 'created' WHEN NEW.status<>OLD.status THEN 'status_changed' ELSE 'edited' END,
 CASE WHEN TG_OP='INSERT' THEN NULL ELSE OLD.status END,NEW.status,to_jsonb(NEW)); RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_resource_history() FROM PUBLIC,anon,authenticated,conflumix_app;
CREATE POLICY haven_resource_history_donor_read ON app.haven_resource_event FOR SELECT TO conflumix_app
 USING(EXISTS(SELECT 1 FROM app.donation_resource r WHERE r.id=resource_id AND r.donor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid));

-- Included in the same approved additive Task 2 migration transaction.
CREATE TABLE app.haven_sponsorship(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),sponsor_user_id uuid NOT NULL REFERENCES app.app_user(id),
 recipient_user_id uuid NOT NULL REFERENCES app.app_user(id),organization_id uuid NOT NULL REFERENCES app.organization(id),need_id uuid NOT NULL REFERENCES app.donation_need(id),
 mode text NOT NULL CHECK(mode IN ('trove','reuse')),listing_id uuid NOT NULL,variant_id uuid,
 quantity integer NOT NULL CHECK(quantity BETWEEN 1 AND 100),state text NOT NULL DEFAULT 'requested' CHECK(state IN ('requested','approved','ordered','sandbox_confirmed','cancelled','reconciliation_required')),
 version integer NOT NULL DEFAULT 1,client_request_id uuid NOT NULL,request_digest text NOT NULL,
 recipient_consent_at timestamptz,delivery_snapshot jsonb,delivery_city text,
 order_id uuid REFERENCES app.sales_order(id),reuse_transaction_id uuid REFERENCES app.reuse_transaction(id),
 created_at timestamptz NOT NULL DEFAULT now(),updated_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(sponsor_user_id,client_request_id),UNIQUE(order_id),UNIQUE(reuse_transaction_id),
 CHECK(num_nonnulls(order_id,reuse_transaction_id)<=1),CHECK(mode='trove' OR variant_id IS NULL)
);
CREATE TABLE app.haven_sponsorship_allocation(
 sponsorship_id uuid PRIMARY KEY REFERENCES app.haven_sponsorship(id),need_id uuid NOT NULL REFERENCES app.donation_need(id),
 quantity integer NOT NULL CHECK(quantity>0),state text NOT NULL DEFAULT 'reserved' CHECK(state IN ('reserved','funded','released')),
 created_at timestamptz NOT NULL DEFAULT now(),released_at timestamptz
);
CREATE INDEX idx_haven_sponsor_need ON app.haven_sponsorship_allocation(need_id,state);
ALTER TABLE app.haven_sponsorship ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.haven_sponsorship_allocation ENABLE ROW LEVEL SECURITY;
CREATE POLICY haven_sponsor_participants ON app.haven_sponsorship TO conflumix_app
 USING(nullif(current_setting('app.haven_actor',true),'')::uuid IN(sponsor_user_id,recipient_user_id))
 WITH CHECK(nullif(current_setting('app.haven_actor',true),'')::uuid IN(sponsor_user_id,recipient_user_id));
CREATE POLICY haven_sponsor_allocation_read ON app.haven_sponsorship_allocation FOR SELECT TO conflumix_app
 USING(EXISTS(SELECT 1 FROM app.haven_sponsorship s WHERE s.id=sponsorship_id));
REVOKE ALL ON app.haven_sponsorship,app.haven_sponsorship_allocation FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT,INSERT ON app.haven_sponsorship TO conflumix_app;
GRANT UPDATE(state,version,recipient_consent_at,delivery_snapshot,delivery_city,order_id,reuse_transaction_id,updated_at) ON app.haven_sponsorship TO conflumix_app;
GRANT SELECT ON app.haven_sponsorship_allocation TO conflumix_app;
CREATE FUNCTION app.haven_sponsorship_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.haven_actor',true),'')::uuid;
BEGIN
 IF TG_OP='INSERT' THEN
  IF actor IS DISTINCT FROM NEW.sponsor_user_id OR NEW.sponsor_user_id=NEW.recipient_user_id OR NEW.state<>'requested' OR NEW.version<>1
   OR NEW.delivery_snapshot IS NOT NULL OR NEW.order_id IS NOT NULL OR NEW.reuse_transaction_id IS NOT NULL
   OR NOT EXISTS(SELECT 1 FROM app.app_user WHERE id=actor AND status='active')
   OR NOT EXISTS(SELECT 1 FROM app.donation_need n JOIN app.organization o ON o.id=n.organization_id WHERE n.id=NEW.need_id AND o.id=NEW.organization_id AND o.created_by=NEW.recipient_user_id AND app.haven_public_organization_eligible(o.id))
   THEN RAISE EXCEPTION 'Invalid sponsorship request' USING ERRCODE='23514'; END IF;
 ELSE
  IF NEW.version<>OLD.version+1 OR (to_jsonb(NEW)-ARRAY['state','version','recipient_consent_at','delivery_snapshot','delivery_city','order_id','reuse_transaction_id','updated_at'])
   IS DISTINCT FROM (to_jsonb(OLD)-ARRAY['state','version','recipient_consent_at','delivery_snapshot','delivery_city','order_id','reuse_transaction_id','updated_at'])
   THEN RAISE EXCEPTION 'Immutable sponsorship identity' USING ERRCODE='23514'; END IF;
  IF NOT(OLD.state='requested' AND NEW.state IN ('approved','cancelled') AND actor=OLD.recipient_user_id
    OR OLD.state IN ('requested','approved') AND NEW.state='cancelled' AND actor=OLD.sponsor_user_id
    OR OLD.state='approved' AND NEW.state='ordered' AND actor=OLD.sponsor_user_id
    OR pg_trigger_depth()>1 AND OLD.state IN ('ordered','reconciliation_required') AND NEW.state IN ('sandbox_confirmed','cancelled','reconciliation_required'))
   THEN RAISE EXCEPTION 'Unauthorized sponsorship transition' USING ERRCODE='42501'; END IF;
  IF OLD.state<>'requested' AND (NEW.delivery_snapshot,NEW.delivery_city,NEW.recipient_consent_at) IS DISTINCT FROM (OLD.delivery_snapshot,OLD.delivery_city,OLD.recipient_consent_at)
   THEN RAISE EXCEPTION 'Recipient consent snapshot is immutable' USING ERRCODE='23514'; END IF;
  IF NEW.state='approved' AND (NEW.recipient_consent_at IS NULL OR NEW.delivery_city IS NULL OR jsonb_typeof(NEW.delivery_snapshot) IS DISTINCT FROM 'object') THEN RAISE EXCEPTION 'Recipient delivery consent required' USING ERRCODE='23514'; END IF;
 END IF;
 RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_sponsorship_guard BEFORE INSERT OR UPDATE ON app.haven_sponsorship FOR EACH ROW EXECUTE FUNCTION app.haven_sponsorship_guard();

-- Narrow trigger owns cross-participant need holds; the runtime cannot directly
-- insert/update allocation rows or manufacture fulfillment.
CREATE FUNCTION app.haven_sponsor_order_guard() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE need app.donation_need%ROWTYPE; held numeric; matched boolean;
BEGIN
 IF NEW.state='ordered' AND OLD.state='approved' THEN
  SELECT * INTO need FROM app.donation_need WHERE id=NEW.need_id FOR UPDATE;
  IF need.status NOT IN ('published','approved','matched','allocated') OR NOT app.haven_public_organization_eligible(NEW.organization_id)
   OR need.version IS DISTINCT FROM nullif(current_setting('app.haven_sponsor_need_version',true),'')::integer THEN RAISE EXCEPTION 'Need unavailable or requirements changed' USING ERRCODE='23514'; END IF;
  held=app.haven_reserved_need_quantity(NEW.need_id);
  IF need.quantity_required-need.quantity_fulfilled-held<NEW.quantity THEN RAISE EXCEPTION 'Need over-allocation' USING ERRCODE='23514'; END IF;
  IF NEW.mode='trove' THEN
   SELECT EXISTS(SELECT 1 FROM app.sales_order o JOIN app.sales_order_item i ON i.order_id=o.id WHERE o.id=NEW.order_id AND o.buyer_user_id=NEW.sponsor_user_id AND o.payment_method='safepay_sandbox'
    AND i.listing_id=NEW.listing_id AND i.variant_id IS NOT DISTINCT FROM NEW.variant_id AND i.quantity=NEW.quantity
    AND (SELECT count(*) FROM app.sales_order_item WHERE order_id=o.id)=1 AND o.recipient_name_snapshot=NEW.delivery_snapshot->>'recipientName'
    AND o.address_snapshot->>'line1'=NEW.delivery_snapshot->>'line1') INTO matched;
  ELSE
   SELECT EXISTS(SELECT 1 FROM app.reuse_transaction t WHERE t.id=NEW.reuse_transaction_id AND t.buyer_user_id=NEW.sponsor_user_id AND t.listing_id=NEW.listing_id AND t.quantity=NEW.quantity
    AND t.payment_method='safepay_sandbox' AND t.recipient_name_snapshot=NEW.delivery_snapshot->>'recipientName'
    AND t.address_snapshot->>'line1'=NEW.delivery_snapshot->>'line1') INTO matched;
  END IF;
  IF matched IS NOT TRUE THEN RAISE EXCEPTION 'Sponsorship requires exact commercial order/beneficiary' USING ERRCODE='23514'; END IF;
  INSERT INTO app.haven_sponsorship_allocation(sponsorship_id,need_id,quantity) VALUES(NEW.id,NEW.need_id,NEW.quantity);
 END IF; RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_sponsor_order AFTER UPDATE ON app.haven_sponsorship FOR EACH ROW EXECUTE FUNCTION app.haven_sponsor_order_guard();

CREATE OR REPLACE FUNCTION app.haven_reserved_need_quantity(need uuid) RETURNS numeric LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT CASE WHEN EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need AND (app.haven_public_organization_eligible(n.organization_id) OR EXISTS(SELECT 1 FROM app.organization o WHERE o.id=n.organization_id AND o.created_by=nullif(current_setting('app.haven_actor',true),'')::uuid)))
 THEN (SELECT coalesce(sum(quantity),0) FROM app.donation_allocation WHERE need_id=need AND status='reserved')+
 (SELECT coalesce(sum(quantity),0) FROM app.haven_sponsorship_allocation WHERE need_id=need AND state IN ('reserved','funded')) ELSE 0 END
$$;

CREATE FUNCTION app.haven_sponsor_commerce_sync() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE sponsorship uuid; current_state text; desired text;
BEGIN
 IF TG_TABLE_NAME='payment' THEN
  IF NEW.mode NOT IN ('trove','reuse') THEN RETURN NEW; END IF;
  SELECT id,state INTO sponsorship,current_state FROM app.haven_sponsorship WHERE order_id=NEW.subject_id OR reuse_transaction_id=NEW.subject_id FOR UPDATE;
  desired=CASE NEW.state WHEN 'sandbox_confirmed' THEN 'sandbox_confirmed' WHEN 'reconciliation_required' THEN 'reconciliation_required' ELSE NULL END;
 ELSE
  SELECT id,state INTO sponsorship,current_state FROM app.haven_sponsorship WHERE order_id=NEW.id OR reuse_transaction_id=NEW.id FOR UPDATE;
  desired=CASE WHEN NEW.inventory_restored_at IS NOT NULL THEN 'cancelled' ELSE NULL END;
 END IF;
 IF sponsorship IS NOT NULL AND desired IS NOT NULL AND current_state IN ('ordered','reconciliation_required') AND desired<>current_state THEN
  UPDATE app.haven_sponsorship SET state=desired,version=version+1,updated_at=now() WHERE id=sponsorship;
  UPDATE app.haven_sponsorship_allocation SET state=CASE WHEN desired='sandbox_confirmed' THEN 'funded' WHEN desired='cancelled' THEN 'released' ELSE state END,
   released_at=CASE WHEN desired='cancelled' THEN now() ELSE released_at END WHERE sponsorship_id=sponsorship;
 END IF; RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_sponsor_payment AFTER UPDATE ON app.payment FOR EACH ROW EXECUTE FUNCTION app.haven_sponsor_commerce_sync();
CREATE TRIGGER trg_haven_sponsor_trove_release AFTER UPDATE ON app.sales_order FOR EACH ROW EXECUTE FUNCTION app.haven_sponsor_commerce_sync();
CREATE TRIGGER trg_haven_sponsor_reuse_release AFTER UPDATE ON app.reuse_transaction FOR EACH ROW EXECUTE FUNCTION app.haven_sponsor_commerce_sync();
CREATE FUNCTION app.haven_sponsor_need_guard() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN
 IF EXISTS(SELECT 1 FROM app.haven_sponsorship_allocation WHERE need_id=OLD.id AND state IN ('reserved','funded')) AND
  ((NEW.category_id,NEW.unit,NEW.quantity_required,NEW.marketplace_requirements,NEW.accepted_modes,NEW.attributes) IS DISTINCT FROM (OLD.category_id,OLD.unit,OLD.quantity_required,OLD.marketplace_requirements,OLD.accepted_modes,OLD.attributes) OR NEW.status IN ('closed','cancelled'))
  THEN RAISE EXCEPTION 'Resolve sponsored allocations before changing need semantics' USING ERRCODE='23514'; END IF; RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_sponsor_need BEFORE UPDATE ON app.donation_need FOR EACH ROW EXECUTE FUNCTION app.haven_sponsor_need_guard();
REVOKE ALL ON FUNCTION app.haven_sponsorship_guard(),app.haven_sponsor_order_guard(),app.haven_sponsor_commerce_sync(),app.haven_sponsor_need_guard() FROM PUBLIC,anon,authenticated,conflumix_app;
CREATE FUNCTION app.haven_order_is_sponsored(order_key uuid) RETURNS boolean LANGUAGE sql STABLE SECURITY DEFINER SET search_path=pg_catalog,app AS $$
 SELECT EXISTS(SELECT 1 FROM app.haven_sponsorship WHERE order_id=order_key OR reuse_transaction_id=order_key)
$$;
REVOKE ALL ON FUNCTION app.haven_order_is_sponsored(uuid) FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.haven_order_is_sponsored(uuid) TO conflumix_app;


COMMIT;
