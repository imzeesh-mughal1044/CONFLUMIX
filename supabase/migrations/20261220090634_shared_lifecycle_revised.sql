-- REVISED BE-SHR-05 PROPOSAL. NOT APPLIED. Requires Zeeshan approval of this revision.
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
 CHECK(state<>'linked' OR destination_id IS NOT NULL),
 CHECK(state<>'pending' OR destination_id IS NULL)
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
   OR NOT (OLD.state='pending' AND NEW.state IN ('linked','cancelled') OR OLD.state='linked' AND NEW.state='cancelled')
   OR OLD.state='linked' AND NEW.destination_id IS DISTINCT FROM OLD.destination_id
  THEN RAISE EXCEPTION 'Immutable acquisition provenance or invalid transition' USING ERRCODE='23514'; END IF;
 END IF;
 IF TG_OP='UPDATE' AND OLD.state='linked' AND NEW.state='cancelled' AND pg_trigger_depth()<2 THEN
  RAISE EXCEPTION 'Withdraw the destination using its existing management workflow first' USING ERRCODE='23514';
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


-- A shared transactional write fence prevents stale-snapshot quantity checks, including at
-- REPEATABLE READ: a concurrent fence update produces a serialization failure rather than
-- allowing two incompatible source/destination transactions to commit.
CREATE TABLE app.lifecycle_write_fence(singleton boolean PRIMARY KEY DEFAULT true CHECK(singleton),revision bigint NOT NULL DEFAULT 0);
INSERT INTO app.lifecycle_write_fence(singleton) VALUES(true);
REVOKE ALL ON app.lifecycle_write_fence FROM PUBLIC,anon,authenticated,conflumix_app,conflumix_api_login,conflumix_analytics;
CREATE FUNCTION app.lifecycle_write_lock() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN UPDATE app.lifecycle_write_fence SET revision=revision+1 WHERE singleton;RETURN NULL;END $$;

-- Definer guard has fixed SQL and returns no data. It must see all provenance rows even
-- when an unrelated existing marketplace handler has no lifecycle actor GUC.
CREATE FUNCTION app.validate_lifecycle_integrity() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE entry record; actor uuid; available integer; used bigint;
BEGIN
 FOR entry IN SELECT owner_user_id,source_mode,source_id,sum(quantity)::bigint AS committed
  FROM app.acquisition_transition WHERE state<>'cancelled' GROUP BY owner_user_id,source_mode,source_id LOOP
  actor:=entry.owner_user_id;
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
        
  ) acquisition WHERE id=entry.source_id AND mode=entry.source_mode;
  IF available IS NULL OR available<entry.committed THEN RAISE EXCEPTION 'Acquisition quantity or return/refund eligibility changed' USING ERRCODE='23514';END IF;
 END LOOP;
 IF EXISTS(SELECT 1 FROM app.acquisition_transition t WHERE t.state='linked' AND NOT (
  t.target_mode='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing l LEFT JOIN app.seller_profile s ON s.id=l.seller_profile_id WHERE l.id=t.destination_id AND coalesce(l.owner_user_id,s.user_id)=t.owner_user_id AND l.quantity=t.quantity)
  OR t.target_mode='haven' AND EXISTS(SELECT 1 FROM app.donation_resource r WHERE r.id=t.destination_id AND r.donor_user_id=t.owner_user_id AND r.total_quantity=t.quantity)
 )) THEN RAISE EXCEPTION 'Linked destination ownership/quantity mismatch' USING ERRCODE='23514';END IF;
 IF EXISTS(SELECT 1 FROM app.acquisition_transition t WHERE t.state='cancelled' AND t.destination_id IS NOT NULL AND (
  t.target_mode='reuse' AND EXISTS(SELECT 1 FROM app.reuse_listing l WHERE l.id=t.destination_id AND l.status IN ('active','reserved','sold'))
  OR t.target_mode='haven' AND EXISTS(SELECT 1 FROM app.donation_resource r WHERE r.id=t.destination_id AND r.status='active')
 )) THEN RAISE EXCEPTION 'Released destination cannot be republished without new provenance' USING ERRCODE='23514';END IF;
 RETURN NULL;
END $$;

CREATE FUNCTION app.release_lifecycle_destination() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
DECLARE target text; owner uuid; previous_actor text;
BEGIN
 target:=CASE WHEN TG_TABLE_NAME='reuse_listing' THEN 'reuse' ELSE 'haven' END;
 previous_actor:=current_setting('app.lifecycle_actor',true);
 SELECT owner_user_id INTO owner FROM app.acquisition_transition WHERE target_mode=target AND destination_id=OLD.id AND state='linked';
 IF owner IS NULL THEN IF TG_OP='DELETE' THEN RETURN OLD;ELSE RETURN NEW;END IF;END IF;
 PERFORM set_config('app.lifecycle_actor',owner::text,true);
 IF TG_OP='DELETE' THEN
  -- Preserve the destination ID in the cancelled journal before the existing private draft deletion.
  IF OLD.status='draft' AND OLD.published_at IS NULL THEN
   UPDATE app.acquisition_transition SET state='cancelled' WHERE target_mode=target AND destination_id=OLD.id AND state='linked';
  END IF;
  PERFORM set_config('app.lifecycle_actor',coalesce(previous_actor,''),true);RETURN OLD;
 END IF;
 IF target='haven' AND NEW.status='archived' AND NEW.available_quantity=NEW.total_quantity
  AND NOT EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.resource_id=NEW.id AND c.status IN ('pending','approved','completed'))
  AND NOT EXISTS(SELECT 1 FROM app.donation_allocation a WHERE a.resource_id=NEW.id AND a.status IN ('reserved','handed_over')) THEN
  UPDATE app.acquisition_transition SET state='cancelled' WHERE target_mode=target AND destination_id=NEW.id AND state='linked';
 END IF;
 PERFORM set_config('app.lifecycle_actor',coalesce(previous_actor,''),true);RETURN NEW;
END $$;
CREATE TRIGGER lifecycle_release_reuse_draft BEFORE DELETE ON app.reuse_listing FOR EACH ROW EXECUTE FUNCTION app.release_lifecycle_destination();
CREATE TRIGGER lifecycle_release_haven_draft BEFORE DELETE ON app.donation_resource FOR EACH ROW EXECUTE FUNCTION app.release_lifecycle_destination();
CREATE TRIGGER lifecycle_release_haven_withdraw AFTER UPDATE ON app.donation_resource FOR EACH ROW EXECUTE FUNCTION app.release_lifecycle_destination();
CREATE TRIGGER lifecycle_lock_acquisition_transition BEFORE INSERT OR UPDATE OR DELETE ON app.acquisition_transition FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_acquisition_transition AFTER INSERT OR UPDATE OR DELETE ON app.acquisition_transition FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_reuse_listing BEFORE INSERT OR UPDATE OR DELETE ON app.reuse_listing FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_reuse_listing AFTER INSERT OR UPDATE OR DELETE ON app.reuse_listing FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_donation_resource BEFORE INSERT OR UPDATE OR DELETE ON app.donation_resource FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_donation_resource AFTER INSERT OR UPDATE OR DELETE ON app.donation_resource FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_sales_order BEFORE INSERT OR UPDATE OR DELETE ON app.sales_order FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_sales_order AFTER INSERT OR UPDATE OR DELETE ON app.sales_order FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_sales_order_item BEFORE INSERT OR UPDATE OR DELETE ON app.sales_order_item FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_sales_order_item AFTER INSERT OR UPDATE OR DELETE ON app.sales_order_item FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_reuse_transaction BEFORE INSERT OR UPDATE OR DELETE ON app.reuse_transaction FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_reuse_transaction AFTER INSERT OR UPDATE OR DELETE ON app.reuse_transaction FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_shipment BEFORE INSERT OR UPDATE OR DELETE ON app.shipment FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_shipment AFTER INSERT OR UPDATE OR DELETE ON app.shipment FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_return_request BEFORE INSERT OR UPDATE OR DELETE ON app.return_request FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_return_request AFTER INSERT OR UPDATE OR DELETE ON app.return_request FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_trove_refund_resolution BEFORE INSERT OR UPDATE OR DELETE ON app.trove_refund_resolution FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_trove_refund_resolution AFTER INSERT OR UPDATE OR DELETE ON app.trove_refund_resolution FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
CREATE TRIGGER lifecycle_lock_reuse_refund_resolution BEFORE INSERT OR UPDATE OR DELETE ON app.reuse_refund_resolution FOR EACH STATEMENT EXECUTE FUNCTION app.lifecycle_write_lock();
CREATE TRIGGER lifecycle_validate_reuse_refund_resolution AFTER INSERT OR UPDATE OR DELETE ON app.reuse_refund_resolution FOR EACH STATEMENT EXECUTE FUNCTION app.validate_lifecycle_integrity();
REVOKE ALL ON FUNCTION app.lifecycle_write_lock(),app.validate_lifecycle_integrity(),app.release_lifecycle_destination() FROM PUBLIC,anon,authenticated,conflumix_app,conflumix_api_login,conflumix_analytics;
COMMIT;
