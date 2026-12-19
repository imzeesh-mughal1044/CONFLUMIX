-- ARCHIVED preparation input. Applied migrations 20261218204605 and 20261218211037 are authoritative. DO NOT REPLAY.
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
