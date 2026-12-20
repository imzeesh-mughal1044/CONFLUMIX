-- BE-SHR-05: additive proposal only. NOT APPLIED. Requires explicit project-lead review/approval.
-- Existing listing-level item_transition cannot represent separate buyer acquisition quantities.
-- This sidecar links acquisitions to existing RELAY/HAVEN destinations; it is not a donation/payment workflow.
BEGIN;
CREATE TABLE app.acquisition_transition (
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 owner_user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
 source_mode text NOT NULL CHECK(source_mode IN ('trove','reuse')),
 source_id uuid NOT NULL,
 target_mode text NOT NULL CHECK(target_mode IN ('reuse','haven')),
 quantity integer NOT NULL CHECK(quantity BETWEEN 1 AND 100000),
 request_id uuid NOT NULL CHECK(request_id<>'00000000-0000-0000-0000-000000000000'),
 destination_id uuid,
 state text NOT NULL DEFAULT 'pending' CHECK(state IN ('pending','linked','cancelled')),
 source_snapshot jsonb NOT NULL CHECK(jsonb_typeof(source_snapshot)='object'),
 created_at timestamptz NOT NULL DEFAULT now(),updated_at timestamptz NOT NULL DEFAULT now(),
 UNIQUE(owner_user_id,request_id),
 CHECK(source_mode='trove' OR target_mode='haven'),
 CHECK((state='linked')=(destination_id IS NOT NULL))
);
CREATE UNIQUE INDEX uq_acquisition_destination ON app.acquisition_transition(target_mode,destination_id) WHERE destination_id IS NOT NULL;
CREATE INDEX idx_acquisition_source ON app.acquisition_transition(owner_user_id,source_mode,source_id,state);
ALTER TABLE app.acquisition_transition ENABLE ROW LEVEL SECURITY;
CREATE POLICY acquisition_actor ON app.acquisition_transition TO conflumix_app
 USING(owner_user_id=nullif(current_setting('app.lifecycle_actor',true),'')::uuid)
 WITH CHECK(owner_user_id=nullif(current_setting('app.lifecycle_actor',true),'')::uuid);
CREATE FUNCTION app.guard_acquisition_transition() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE actor uuid:=nullif(current_setting('app.lifecycle_actor',true),'')::uuid; available integer; committed integer;
BEGIN
 IF actor IS NULL OR NEW.owner_user_id IS DISTINCT FROM actor THEN RAISE EXCEPTION 'Acquisition owner required' USING ERRCODE='42501'; END IF;
 PERFORM pg_advisory_xact_lock(hashtextextended(NEW.source_mode||NEW.source_id::text,0));
 IF TG_OP='UPDATE' THEN
  IF (NEW.id,NEW.owner_user_id,NEW.source_mode,NEW.source_id,NEW.target_mode,NEW.quantity,NEW.request_id,NEW.source_snapshot,NEW.created_at)
     IS DISTINCT FROM (OLD.id,OLD.owner_user_id,OLD.source_mode,OLD.source_id,OLD.target_mode,OLD.quantity,OLD.request_id,OLD.source_snapshot,OLD.created_at)
   OR OLD.state<>'pending' OR NEW.state NOT IN ('linked','cancelled')
  THEN RAISE EXCEPTION 'Immutable acquisition provenance or invalid transition' USING ERRCODE='23514'; END IF;
 END IF;
 IF NEW.state<>'cancelled' THEN
  SELECT quantity INTO available FROM (

        SELECT i.id AS id,'trove'::text AS mode,i.listing_id AS listing_id,
          i.title_snapshot AS title,i.quantity AS quantity,o.completed_at AS acquired_at,o.reference,
          '/account/orders/'||o.id AS transaction_href
        FROM app.sales_order_item i JOIN app.sales_order o ON o.id=i.order_id
        WHERE o.buyer_user_id=actor AND o.status='completed' AND o.completed_at IS NOT NULL
          AND i.listing_id IS NOT NULL AND o.inventory_restored_at IS NULL
          AND EXISTS(SELECT 1 FROM app.shipment s WHERE s.order_id=o.id AND s.status='delivered')
          AND (o.payment_method='cod' AND o.payment_state='offline_recorded'
            OR o.payment_method='safepay_sandbox' AND o.payment_state='sandbox_confirmed')
          AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.order_item_id=i.id AND r.status NOT IN ('rejected','cancelled'))
          AND NOT EXISTS(SELECT 1 FROM app.trove_refund_resolution r WHERE r.order_id=o.id)
        UNION ALL
        SELECT t.id,'reuse',t.listing_id,l.title,t.quantity,t.completed_at,t.reference,
          '/account/reuse/orders/'||t.id
        FROM app.reuse_transaction t JOIN app.reuse_listing l ON l.id=t.listing_id
        WHERE t.buyer_user_id=actor AND t.status='completed' AND t.completed_at IS NOT NULL
          AND t.payment_state IN ('offline_recorded','sandbox_confirmed') AND t.inventory_restored_at IS NULL
          AND NOT EXISTS(SELECT 1 FROM app.return_request r WHERE r.reuse_transaction_id=t.id AND r.status NOT IN ('rejected','cancelled'))
          AND NOT EXISTS(SELECT 1 FROM app.reuse_refund_resolution r WHERE r.transaction_id=t.id)
        
  ) acquisition WHERE id=NEW.source_id AND mode=NEW.source_mode;
  SELECT coalesce(sum(quantity),0) INTO committed FROM app.acquisition_transition
   WHERE source_mode=NEW.source_mode AND source_id=NEW.source_id AND state<>'cancelled' AND id<>NEW.id;
  IF available IS NULL OR NEW.quantity>available-committed THEN RAISE EXCEPTION 'Acquisition unavailable or quantity exhausted' USING ERRCODE='23514'; END IF;
 END IF;
 -- Destination records must already exist in the same API transaction, owned by the same actor.
 IF NEW.state='linked' AND NOT (
  NEW.target_mode='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id
    WHERE l.id=NEW.destination_id AND coalesce(l.owner_user_id,s.user_id)=actor AND l.quantity=NEW.quantity AND l.status='draft')
  OR NEW.target_mode='haven' AND EXISTS(SELECT 1 FROM app.donation_resource r
    WHERE r.id=NEW.destination_id AND r.donor_user_id=actor AND r.total_quantity=NEW.quantity AND r.status='draft')
 ) THEN RAISE EXCEPTION 'Owned compatible destination draft required' USING ERRCODE='23514'; END IF;
 NEW.updated_at=now();RETURN NEW;
END $$;
CREATE TRIGGER acquisition_transition_guard BEFORE INSERT OR UPDATE ON app.acquisition_transition FOR EACH ROW EXECUTE FUNCTION app.guard_acquisition_transition();
REVOKE ALL ON app.acquisition_transition FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT,INSERT ON app.acquisition_transition TO conflumix_app;
GRANT UPDATE(state,destination_id,updated_at) ON app.acquisition_transition TO conflumix_app;
REVOKE ALL ON FUNCTION app.guard_acquisition_transition() FROM PUBLIC,anon,authenticated,conflumix_analytics;
GRANT EXECUTE ON FUNCTION app.guard_acquisition_transition() TO conflumix_app;
COMMIT;
