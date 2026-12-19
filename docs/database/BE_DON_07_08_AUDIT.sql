-- ARCHIVED preparation input. Applied migrations 20261218204605 and 20261218211037 are authoritative. DO NOT REPLAY.
BEGIN;
CREATE TABLE app.haven_sponsorship_event(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),sponsorship_id uuid NOT NULL REFERENCES app.haven_sponsorship(id),
 from_state text,to_state text NOT NULL,actor_user_id uuid REFERENCES app.app_user(id),
 source text NOT NULL CHECK(source IN ('participant','commercial_lifecycle')),occurred_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_haven_sponsor_history ON app.haven_sponsorship_event(sponsorship_id,occurred_at,id);
ALTER TABLE app.haven_sponsorship_event ENABLE ROW LEVEL SECURITY;
CREATE POLICY haven_sponsor_history_read ON app.haven_sponsorship_event FOR SELECT TO conflumix_app
 USING(EXISTS(SELECT 1 FROM app.haven_sponsorship s WHERE s.id=sponsorship_id));
REVOKE ALL ON app.haven_sponsorship_event FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT ON app.haven_sponsorship_event TO conflumix_app;
CREATE FUNCTION app.haven_sponsor_history() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
BEGIN
 INSERT INTO app.haven_sponsorship_event(sponsorship_id,from_state,to_state,actor_user_id,source)
 VALUES(NEW.id,CASE WHEN TG_OP='INSERT' THEN NULL ELSE OLD.state END,NEW.state,
  nullif(current_setting('app.haven_actor',true),'')::uuid,CASE WHEN pg_trigger_depth()>1 THEN 'commercial_lifecycle' ELSE 'participant' END);
 RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_sponsor_history AFTER INSERT OR UPDATE ON app.haven_sponsorship FOR EACH ROW EXECUTE FUNCTION app.haven_sponsor_history();
REVOKE ALL ON FUNCTION app.haven_sponsor_history() FROM PUBLIC,anon,authenticated,conflumix_app;

-- Preserve original consent rules, while permitting an authoritative commercial
-- cancellation to release a sponsored hold after a confirmed payment. Payment
-- records remain immutable evidence; this does not initiate or pretend a refund.
CREATE OR REPLACE FUNCTION app.haven_sponsorship_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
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
    OR pg_trigger_depth()>1 AND OLD.state IN ('ordered','reconciliation_required') AND NEW.state IN ('sandbox_confirmed','cancelled','reconciliation_required')
    OR pg_trigger_depth()>1 AND OLD.state='sandbox_confirmed' AND NEW.state='cancelled')
   THEN RAISE EXCEPTION 'Unauthorized sponsorship transition' USING ERRCODE='42501'; END IF;
  IF OLD.state<>'requested' AND (NEW.delivery_snapshot,NEW.delivery_city,NEW.recipient_consent_at) IS DISTINCT FROM (OLD.delivery_snapshot,OLD.delivery_city,OLD.recipient_consent_at)
   THEN RAISE EXCEPTION 'Recipient consent snapshot is immutable' USING ERRCODE='23514'; END IF;
  IF NEW.state='approved' AND (NEW.recipient_consent_at IS NULL OR NEW.delivery_city IS NULL OR jsonb_typeof(NEW.delivery_snapshot) IS DISTINCT FROM 'object') THEN RAISE EXCEPTION 'Recipient delivery consent required' USING ERRCODE='23514'; END IF;
 END IF; RETURN NEW;
END $$;
CREATE OR REPLACE FUNCTION app.haven_sponsor_commerce_sync() RETURNS trigger LANGUAGE plpgsql SECURITY DEFINER SET search_path=pg_catalog,app AS $$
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
 IF sponsorship IS NOT NULL AND desired IS NOT NULL AND (current_state IN ('ordered','reconciliation_required') OR current_state='sandbox_confirmed' AND desired='cancelled') AND desired<>current_state THEN
  UPDATE app.haven_sponsorship SET state=desired,version=version+1,updated_at=now() WHERE id=sponsorship;
  UPDATE app.haven_sponsorship_allocation SET state=CASE WHEN desired='sandbox_confirmed' THEN 'funded' WHEN desired='cancelled' THEN 'released' ELSE state END,
   released_at=CASE WHEN desired='cancelled' THEN now() ELSE released_at END WHERE sponsorship_id=sponsorship;
  IF desired IN ('sandbox_confirmed','cancelled') THEN
   INSERT INTO app.notification(recipient_user_id,type_code,title,body,entity_type,entity_id,deep_link,mode,dedupe_key)
   SELECT participant,CASE WHEN desired='sandbox_confirmed' THEN 'haven_sponsorship_confirmed' ELSE 'haven_allocation_cancelled' END,
    CASE WHEN desired='sandbox_confirmed' THEN 'Sponsored Sandbox purchase verified' ELSE 'Sponsored allocation released' END,
    'Commercial payment, allocation, refund obligations and physical receipt remain separate.',
    'haven_sponsorship',s.id,CASE WHEN participant=s.recipient_user_id THEN '/dashboard/donations/contributions' ELSE '/account/donations/contributions' END,'haven',
    'haven:sponsor:'||s.id::text||':'||desired
   FROM app.haven_sponsorship s CROSS JOIN LATERAL unnest(ARRAY[s.sponsor_user_id,s.recipient_user_id]) participant WHERE s.id=sponsorship
   ON CONFLICT(recipient_user_id,dedupe_key) WHERE dedupe_key IS NOT NULL DO NOTHING;
  END IF;
 END IF; RETURN NEW;
END $$;
COMMIT;
