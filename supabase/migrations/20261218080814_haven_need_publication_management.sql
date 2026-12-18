-- Applied via Supabase MCP 20261218080814; do not replay manually.
-- BE-DON-02: lead-authorized additive need publication; preserve legacy states/history.
BEGIN;
ALTER TABLE app.donation_need DROP CONSTRAINT ck_need_status;
ALTER TABLE app.donation_need ADD CONSTRAINT ck_need_status CHECK(status IN ('proposed','approved','matched','allocated','fulfilled','closed','rejected','draft','published','paused','cancelled'));
ALTER TABLE app.donation_need
 ADD COLUMN client_request_id uuid,
 ADD COLUMN cause text NOT NULL DEFAULT '',
 ADD COLUMN resource_name text NOT NULL DEFAULT '',
 ADD COLUMN beneficiaries text NOT NULL DEFAULT '',
 ADD COLUMN delivery_area text NOT NULL DEFAULT '',
 ADD COLUMN accepted_modes text[] NOT NULL DEFAULT ARRAY['trove','reuse'],
 ADD COLUMN acceptable_conditions text[] NOT NULL DEFAULT ARRAY['brand_new_surplus','like_new','good_functional'],
 ADD CONSTRAINT ck_need_modes CHECK(cardinality(accepted_modes) BETWEEN 1 AND 2 AND accepted_modes <@ ARRAY['trove','reuse']::text[]),
 ADD CONSTRAINT ck_need_conditions CHECK(cardinality(acceptable_conditions) BETWEEN 1 AND 4 AND acceptable_conditions <@ ARRAY['brand_new_surplus','like_new','good_functional','minor_repair_needed']::text[]),
 ADD CONSTRAINT ck_need_bounded CHECK(length(title)<=180 AND length(description)<=6000 AND length(intended_use)<=3000 AND length(cause)<=500 AND length(resource_name)<=180 AND length(beneficiaries)<=1000 AND length(delivery_area)<=500 AND length(unit)<=40 AND octet_length(attributes::text)<=16000),
 ADD CONSTRAINT uq_need_request UNIQUE(requester_user_id,client_request_id);
CREATE INDEX idx_haven_need_org_status ON app.donation_need(organization_id,status,created_at DESC,id);
CREATE INDEX idx_haven_need_public ON app.donation_need(category_id,locality_id,urgency,published_at DESC,id) WHERE status IN ('published','approved','matched','allocated');
CREATE TABLE app.haven_need_event(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),need_id uuid NOT NULL REFERENCES app.donation_need(id) ON DELETE RESTRICT,
 actor_user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
 event_type text NOT NULL,from_status text,to_status text NOT NULL,version integer NOT NULL,
 snapshot jsonb NOT NULL,created_at timestamptz NOT NULL DEFAULT now(),UNIQUE(need_id,version));
CREATE TABLE app.haven_need_document(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),need_id uuid NOT NULL REFERENCES app.donation_need(id) ON DELETE RESTRICT,
 object_path text NOT NULL UNIQUE CHECK(object_path ~ '^[0-9a-f-]{36}/[0-9a-f-]{36}$'),
 name text NOT NULL CHECK(length(name) BETWEEN 1 AND 180),mime_type text NOT NULL CHECK(mime_type IN ('image/png','image/jpeg','image/webp','application/pdf')),
 byte_size bigint NOT NULL CHECK(byte_size BETWEEN 1 AND 5242880),created_at timestamptz NOT NULL DEFAULT now(),deleted_at timestamptz);
CREATE INDEX idx_haven_need_document ON app.haven_need_document(need_id,created_at) WHERE deleted_at IS NULL;
ALTER TABLE app.donation_need ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.haven_need_event ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.haven_need_document ENABLE ROW LEVEL SECURITY;
CREATE POLICY haven_need_owner ON app.donation_need TO conflumix_app
 USING(requester_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid)
 WITH CHECK(requester_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid AND EXISTS(
 SELECT 1 FROM app.haven_organization_profile p JOIN app.organization o ON o.id=p.organization_id
 JOIN app.organization_member m ON m.organization_id=o.id AND m.user_id=p.owner_user_id AND m.role='owner' AND m.status='active'
 JOIN app.app_user u ON u.id=p.owner_user_id AND u.status='active'
 WHERE p.organization_id=donation_need.organization_id AND p.owner_user_id=donation_need.requester_user_id AND p.completed_at IS NOT NULL AND o.verification_status NOT IN ('suspended','rejected')));
-- Public mode is transaction-local, set exclusively by the server; browser roles have no schema/table access.
CREATE POLICY haven_need_public ON app.donation_need FOR SELECT TO conflumix_app USING(
 current_setting('app.haven_public',true)='on' AND published_at IS NOT NULL AND status IN ('published','approved','matched','allocated') AND EXISTS(
 SELECT 1 FROM app.organization o JOIN app.organization_member m ON m.organization_id=o.id AND m.user_id=o.created_by AND m.role='owner' AND m.status='active'
 JOIN app.app_user u ON u.id=o.created_by AND u.status='active' WHERE o.id=donation_need.organization_id AND o.verification_status NOT IN ('suspended','rejected')));
CREATE POLICY haven_need_event_owner ON app.haven_need_event TO conflumix_app
 USING(EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need_id))
 WITH CHECK(false);
CREATE POLICY haven_need_document_owner ON app.haven_need_document TO conflumix_app
 USING(EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need_id AND n.requester_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid))
 WITH CHECK(EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need_id AND n.requester_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid));
-- Event append occurs through the invoker trigger, not a privileged function or mutable HTTP history.
ALTER POLICY haven_need_event_owner ON app.haven_need_event WITH CHECK(actor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid AND EXISTS(SELECT 1 FROM app.donation_need n WHERE n.id=need_id AND n.requester_user_id=actor_user_id));
REVOKE ALL ON app.haven_need_event,app.haven_need_document FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT,INSERT ON app.haven_need_event,app.haven_need_document TO conflumix_app;
GRANT UPDATE(deleted_at) ON app.haven_need_document TO conflumix_app;
REVOKE ALL ON app.donation_need FROM PUBLIC,anon,authenticated,conflumix_analytics;
REVOKE DELETE,UPDATE ON app.donation_need FROM conflumix_app;
GRANT UPDATE(title,description,intended_use,category_id,locality_id,quantity_required,unit,urgency,needed_by,urgency_context,handover_requirement,handling_constraints,attributes,status,published_at,version,updated_at,cause,resource_name,beneficiaries,delivery_area,accepted_modes,acceptable_conditions) ON app.donation_need TO conflumix_app;
CREATE FUNCTION app.haven_need_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 IF TG_OP='INSERT' THEN
  IF NEW.quantity_fulfilled<>0 OR NEW.approved_by IS NOT NULL OR NEW.approved_at IS NOT NULL OR NEW.status NOT IN ('draft','published') OR NEW.client_request_id IS NULL OR NEW.organization_id IS NULL OR NEW.version<>1 THEN RAISE EXCEPTION 'Invalid initial need state' USING ERRCODE='23514'; END IF;
 ELSE
  IF NEW.version<>OLD.version+1 OR NEW.status<>OLD.status AND NOT (
    OLD.status='draft' AND NEW.status IN ('published','cancelled') OR
    OLD.status IN ('published','approved','matched','allocated') AND NEW.status IN ('paused','closed','cancelled') OR
    OLD.status='paused' AND NEW.status IN ('published','closed','cancelled')) THEN RAISE EXCEPTION 'Invalid need transition/version' USING ERRCODE='23514'; END IF;
  IF OLD.status IN ('fulfilled','closed','cancelled','rejected') THEN RAISE EXCEPTION 'Need is terminal' USING ERRCODE='23514'; END IF;
  IF EXISTS(SELECT 1 FROM app.donation_allocation a WHERE a.need_id=OLD.id AND a.status IN ('reserved','handed_over')) THEN
   IF NEW.category_id<>OLD.category_id OR NEW.unit<>OLD.unit OR NEW.quantity_required<>OLD.quantity_required OR NEW.attributes<>OLD.attributes OR NEW.accepted_modes<>OLD.accepted_modes OR NEW.acceptable_conditions<>OLD.acceptable_conditions OR NEW.status IN ('closed','cancelled') THEN RAISE EXCEPTION 'Existing contributions require a later allocation resolution workflow' USING ERRCODE='23514'; END IF;
  END IF;
 END IF;
 IF NEW.status='published' AND (length(btrim(NEW.title))<5 OR length(btrim(NEW.description))<20 OR length(btrim(NEW.intended_use))<15 OR NEW.locality_id IS NULL OR length(btrim(NEW.unit))=0 OR length(btrim(NEW.cause))<3 OR length(btrim(NEW.resource_name))<2 OR length(btrim(NEW.beneficiaries))<3 OR length(btrim(NEW.handover_requirement))<3 OR NEW.needed_by<CURRENT_DATE OR NEW.urgency='urgent' AND length(btrim(NEW.urgency_context))<15) THEN RAISE EXCEPTION 'Publication information incomplete' USING ERRCODE='23514'; END IF;
 IF NEW.status='published' THEN NEW.published_at=coalesce(NEW.published_at,now()); END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_need_guard() FROM PUBLIC,anon,authenticated;
CREATE TRIGGER trg_haven_need_guard BEFORE INSERT OR UPDATE ON app.donation_need FOR EACH ROW EXECUTE FUNCTION app.haven_need_guard();
CREATE FUNCTION app.haven_need_history() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 INSERT INTO app.haven_need_event(need_id,actor_user_id,event_type,from_status,to_status,version,snapshot)
 VALUES(NEW.id,NEW.requester_user_id,CASE WHEN TG_OP='INSERT' THEN 'created' WHEN OLD.status<>NEW.status THEN 'status_changed' ELSE 'edited' END,CASE WHEN TG_OP='INSERT' THEN NULL ELSE OLD.status END,NEW.status,NEW.version,to_jsonb(NEW));
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_need_history() FROM PUBLIC,anon,authenticated;
CREATE TRIGGER trg_haven_need_history AFTER INSERT OR UPDATE ON app.donation_need FOR EACH ROW EXECUTE FUNCTION app.haven_need_history();
INSERT INTO storage.buckets(id,name,public,file_size_limit,allowed_mime_types) VALUES('haven-need-documents','haven-need-documents',false,5242880,ARRAY['image/png','image/jpeg','image/webp','application/pdf']);
CREATE FUNCTION app.haven_need_allocation_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
DECLARE requested numeric; received numeric; need_unit text; category uuid; resource_unit text; resource_category uuid; held numeric;
BEGIN
 IF NEW.need_id IS NULL OR NEW.status='cancelled' THEN RETURN NEW; END IF;
 SELECT quantity_required,quantity_fulfilled,unit,category_id INTO requested,received,need_unit,category FROM app.donation_need WHERE id=NEW.need_id FOR UPDATE;
 IF NOT FOUND THEN RAISE EXCEPTION 'Need unavailable' USING ERRCODE='23514'; END IF;
 SELECT unit,category_id INTO resource_unit,resource_category FROM app.donation_resource WHERE id=NEW.resource_id;
 IF need_unit<>resource_unit OR category<>resource_category THEN RAISE EXCEPTION 'Incompatible allocation category/unit' USING ERRCODE='23514'; END IF;
 SELECT coalesce(sum(quantity),0) INTO held FROM app.donation_allocation WHERE need_id=NEW.need_id AND status='reserved' AND id<>NEW.id;
 IF NEW.status='reserved' AND received+held+NEW.quantity>requested THEN RAISE EXCEPTION 'Need over-allocation' USING ERRCODE='23514'; END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.haven_need_allocation_guard() FROM PUBLIC,anon,authenticated;
CREATE TRIGGER trg_haven_need_allocation_guard BEFORE INSERT OR UPDATE ON app.donation_allocation FOR EACH ROW EXECUTE FUNCTION app.haven_need_allocation_guard();
COMMENT ON COLUMN app.donation_need.quantity_fulfilled IS 'Authoritative confirmed receipts; BE-DON-02 does not accept client-written fulfilment.';
COMMIT;
