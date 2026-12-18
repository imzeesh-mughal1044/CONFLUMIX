-- BE-DON-03/04/05. Additive; no historic rows, shared defaults or payment grants changed.
ALTER TABLE app.donation_resource ADD COLUMN client_request_id uuid;
CREATE UNIQUE INDEX uq_haven_resource_request ON app.donation_resource(donor_user_id,client_request_id) WHERE client_request_id IS NOT NULL;
CREATE INDEX idx_haven_resource_owner_updated ON app.donation_resource(donor_user_id,updated_at DESC,id);
CREATE TABLE app.haven_resource_event(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),resource_id uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
 actor_user_id uuid NOT NULL REFERENCES app.app_user(id),version integer NOT NULL,event_type text NOT NULL,
 from_status text,to_status text NOT NULL,snapshot jsonb NOT NULL,created_at timestamptz NOT NULL DEFAULT now(),UNIQUE(resource_id,version));
ALTER TABLE app.donation_resource ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.donation_media ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.haven_resource_event ENABLE ROW LEVEL SECURITY;
CREATE POLICY haven_resource_owner ON app.donation_resource TO conflumix_app
 USING(donor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid)
 WITH CHECK(donor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid AND EXISTS(SELECT 1 FROM app.app_user u WHERE u.id=donor_user_id AND u.status='active'));
CREATE POLICY haven_resource_visible ON app.donation_resource FOR SELECT TO conflumix_app USING(
 status='active' AND published_at IS NOT NULL AND availability IN ('available','limited') AND available_quantity>0
 AND EXISTS(SELECT 1 FROM app.app_user u WHERE u.id=donor_user_id AND u.status='active')
 AND (donor_organization_id IS NULL OR app.haven_public_organization_eligible(donor_organization_id)));
CREATE POLICY haven_resource_media_read ON app.donation_media FOR SELECT TO conflumix_app USING(EXISTS(SELECT 1 FROM app.donation_resource r WHERE r.id=resource_id));
CREATE POLICY haven_resource_media_insert ON app.donation_media FOR INSERT TO conflumix_app WITH CHECK(EXISTS(SELECT 1 FROM app.donation_resource r JOIN app.uploaded_asset a ON a.id=asset_id WHERE r.id=resource_id AND r.donor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid AND a.owner_user_id=r.donor_user_id AND a.bucket='haven-resource-media' AND a.purpose='donation_image' AND a.visibility='private'));
CREATE POLICY haven_resource_event_owner ON app.haven_resource_event TO conflumix_app USING(actor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid) WITH CHECK(actor_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid);
REVOKE ALL ON app.haven_resource_event FROM PUBLIC,anon,authenticated,conflumix_app,conflumix_analytics;
GRANT SELECT,INSERT ON app.haven_resource_event TO conflumix_app;
REVOKE ALL ON app.donation_resource,app.donation_media FROM PUBLIC,anon,authenticated,conflumix_analytics;
REVOKE DELETE,UPDATE ON app.donation_resource FROM conflumix_app;
GRANT UPDATE(title,description,category_id,locality_id,condition,total_quantity,available_quantity,unit,availability,handover_method,availability_window,handover_instructions,handling_constraints,attributes,status,published_at,version,updated_at) ON app.donation_resource TO conflumix_app;
REVOKE DELETE,UPDATE ON app.donation_media FROM conflumix_app;
CREATE FUNCTION app.haven_resource_guard() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 IF TG_OP='INSERT' THEN
  IF NEW.client_request_id IS NULL OR NEW.version<>1 OR NEW.status NOT IN ('draft','active') OR NEW.available_quantity<>NEW.total_quantity OR NEW.donor_type<>'individual' OR NEW.item_id IS NOT NULL OR NEW.donor_organization_id IS NOT NULL THEN RAISE EXCEPTION 'Invalid initial resource state' USING ERRCODE='23514'; END IF;
 ELSE
  IF NEW.version<>OLD.version+1 OR OLD.status NOT IN ('draft','active') OR NEW.status NOT IN ('draft','active','archived') OR OLD.status='active' AND NEW.status='draft' THEN RAISE EXCEPTION 'Invalid resource transition/version' USING ERRCODE='23514'; END IF;
  -- A future claims/allocation group must resolve holds before changing supply semantics.
  IF OLD.total_quantity<>OLD.available_quantity OR EXISTS(SELECT 1 FROM app.donation_claim c WHERE c.resource_id=OLD.id AND c.status NOT IN ('rejected','cancelled')) OR EXISTS(SELECT 1 FROM app.donation_allocation a WHERE a.resource_id=OLD.id AND a.status IN ('reserved','handed_over')) THEN
   RAISE EXCEPTION 'Resource has linked commitments; later resolution workflow required' USING ERRCODE='23514';
  END IF;
 END IF;
 IF NEW.status='active' AND (length(btrim(NEW.title))<5 OR length(btrim(NEW.description))<20 OR NEW.locality_id IS NULL OR length(btrim(coalesce(NEW.handover_method,'')))<3 OR NEW.available_quantity<=0) THEN RAISE EXCEPTION 'Publication information incomplete' USING ERRCODE='23514'; END IF;
 IF NEW.status='active' THEN NEW.published_at=coalesce(NEW.published_at,now()); END IF;
 RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_resource_guard BEFORE INSERT OR UPDATE ON app.donation_resource FOR EACH ROW EXECUTE FUNCTION app.haven_resource_guard();
CREATE FUNCTION app.haven_resource_history() RETURNS trigger LANGUAGE plpgsql SECURITY INVOKER SET search_path=pg_catalog,app AS $$
BEGIN
 INSERT INTO app.haven_resource_event(resource_id,actor_user_id,version,event_type,from_status,to_status,snapshot)
 VALUES(NEW.id,NEW.donor_user_id,NEW.version,CASE WHEN TG_OP='INSERT' THEN 'created' WHEN NEW.status<>OLD.status THEN 'status_changed' ELSE 'edited' END,CASE WHEN TG_OP='INSERT' THEN NULL ELSE OLD.status END,NEW.status,to_jsonb(NEW)); RETURN NEW;
END $$;
CREATE TRIGGER trg_haven_resource_history AFTER INSERT OR UPDATE ON app.donation_resource FOR EACH ROW EXECUTE FUNCTION app.haven_resource_history();
REVOKE ALL ON FUNCTION app.haven_resource_guard(),app.haven_resource_history() FROM PUBLIC,anon,authenticated;
INSERT INTO storage.buckets(id,name,public,file_size_limit,allowed_mime_types) VALUES('haven-resource-media','haven-resource-media',false,5242880,ARRAY['image/png','image/jpeg','image/webp']);
