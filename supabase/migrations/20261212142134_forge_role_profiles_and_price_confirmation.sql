-- Lead-approved FORGE enhancement. Historical task/proposal prices remain legacy snapshots.
ALTER TABLE app.user_profile ADD COLUMN city text CHECK (city IS NULL OR length(city) BETWEEN 1 AND 160);
CREATE TABLE app.forge_role_profile (
 user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
 role text NOT NULL CHECK (role IN ('publisher','solver')),
 introduction text CHECK (length(introduction)<=2000),
 whatsapp text CHECK (length(whatsapp)<=40),
 professional_email text CHECK (length(professional_email)<=254),
 secondary_mobile text CHECK (length(secondary_mobile)<=40),
 secondary_whatsapp text CHECK (length(secondary_whatsapp)<=40),
 experience text CHECK (length(experience)<=4000),
 availability text CHECK (length(availability)<=240),
 category_ids uuid[] NOT NULL DEFAULT '{}', skill_ids uuid[] NOT NULL DEFAULT '{}',
 custom_categories text[] NOT NULL DEFAULT '{}', custom_skills text[] NOT NULL DEFAULT '{}',
 portfolio_links text[] NOT NULL DEFAULT '{}', professional_links text[] NOT NULL DEFAULT '{}',
 completed_at timestamptz NOT NULL DEFAULT now(), updated_at timestamptz NOT NULL DEFAULT now(),
 version integer NOT NULL DEFAULT 1 CHECK (version>0),
 PRIMARY KEY(user_id,role)
);
REVOKE ALL ON app.forge_role_profile FROM PUBLIC,anon,authenticated,conflumix_app;
GRANT SELECT,INSERT,UPDATE ON app.forge_role_profile TO conflumix_api_login;
ALTER TABLE app.forge_role_profile ENABLE ROW LEVEL SECURITY;
CREATE POLICY forge_role_runtime ON app.forge_role_profile TO conflumix_api_login USING (true) WITH CHECK (true);

ALTER TABLE app.task ADD COLUMN pricing_contract_version smallint NOT NULL DEFAULT 0 CHECK(pricing_contract_version IN (0,1));
ALTER TABLE app.task ADD CONSTRAINT ck_forge_new_fixed CHECK(pricing_contract_version=0 OR (budget_type='fixed' AND budget_amount>0));
ALTER TABLE app.task_proposal ADD COLUMN pricing_mode text NOT NULL DEFAULT 'legacy' CHECK(pricing_mode IN ('legacy','offered','range')),
 ADD COLUMN offered_amount numeric(14,2), ADD COLUMN minimum_amount numeric(14,2),
 ADD COLUMN preferred_amount numeric(14,2), ADD COLUMN maximum_amount numeric(14,2);
ALTER TABLE app.task_proposal DROP CONSTRAINT ck_proposal_status;
ALTER TABLE app.task_proposal ADD CONSTRAINT ck_proposal_status CHECK(status IN ('draft','pending','pending_confirmation','accepted','rejected','withdrawn','completed'));
ALTER TABLE app.task_proposal ADD CONSTRAINT ck_proposal_price_contract CHECK (
 pricing_mode='legacy' OR
 (offered_amount>0 AND offered_amount IS NOT NULL AND proposed_compensation IS NOT NULL AND
 ((pricing_mode='offered' AND proposed_compensation=offered_amount AND minimum_amount IS NULL AND preferred_amount IS NULL AND maximum_amount IS NULL) OR
 (pricing_mode='range' AND minimum_amount>0 AND minimum_amount IS NOT NULL AND preferred_amount IS NOT NULL AND maximum_amount IS NOT NULL
 AND minimum_amount<=preferred_amount AND preferred_amount<=maximum_amount AND proposed_compensation=preferred_amount))));
CREATE UNIQUE INDEX uq_forge_open_proposal_including_confirmation ON app.task_proposal(task_id,solver_user_id)
 WHERE status IN ('pending','pending_confirmation','accepted');

CREATE TABLE app.forge_price_confirmation (
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 proposal_id uuid NOT NULL REFERENCES app.task_proposal(id) ON DELETE RESTRICT,
 amount numeric(14,2) NOT NULL CHECK(amount>0),
 proposed_by uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
 status text NOT NULL DEFAULT 'pending' CHECK(status IN ('pending','accepted','declined','cancelled')),
 created_at timestamptz NOT NULL DEFAULT now(), decided_at timestamptz,
 CHECK ((status='pending') = (decided_at IS NULL))
);
CREATE UNIQUE INDEX uq_forge_pending_price ON app.forge_price_confirmation(proposal_id) WHERE status='pending';
REVOKE ALL ON app.forge_price_confirmation FROM PUBLIC,anon,authenticated,conflumix_app;
GRANT SELECT,INSERT,UPDATE ON app.forge_price_confirmation TO conflumix_api_login;
ALTER TABLE app.forge_price_confirmation ENABLE ROW LEVEL SECURITY;
CREATE POLICY forge_price_runtime ON app.forge_price_confirmation TO conflumix_api_login USING(true) WITH CHECK(true);

ALTER TABLE app.task_assignment ADD COLUMN pricing_mode text NOT NULL DEFAULT 'legacy',
 ADD COLUMN offered_amount numeric(14,2), ADD COLUMN minimum_amount numeric(14,2),
 ADD COLUMN preferred_amount numeric(14,2), ADD COLUMN maximum_amount numeric(14,2),
 ADD COLUMN price_confirmation_id uuid REFERENCES app.forge_price_confirmation(id) ON DELETE RESTRICT;
CREATE FUNCTION app.forge_assignment_price_immutable() RETURNS trigger LANGUAGE plpgsql SET search_path=pg_catalog AS $$
BEGIN
 IF ROW(NEW.agreed_compensation,NEW.currency,NEW.pricing_mode,NEW.offered_amount,NEW.minimum_amount,NEW.preferred_amount,NEW.maximum_amount,NEW.price_confirmation_id)
 IS DISTINCT FROM ROW(OLD.agreed_compensation,OLD.currency,OLD.pricing_mode,OLD.offered_amount,OLD.minimum_amount,OLD.preferred_amount,OLD.maximum_amount,OLD.price_confirmation_id)
 THEN RAISE EXCEPTION 'Assignment agreement snapshots are immutable' USING ERRCODE='23514'; END IF;
 RETURN NEW;
END $$;
REVOKE ALL ON FUNCTION app.forge_assignment_price_immutable() FROM PUBLIC,anon,authenticated;
CREATE TRIGGER forge_assignment_price_immutable BEFORE UPDATE ON app.task_assignment FOR EACH ROW EXECUTE FUNCTION app.forge_assignment_price_immutable();

INSERT INTO storage.buckets(id,name,public,file_size_limit,allowed_mime_types)
VALUES('forge-profile-media','forge-profile-media',false,5242880,ARRAY['image/png','image/jpeg','image/webp']);
CREATE POLICY forge_profile_owner_insert ON storage.objects FOR INSERT TO authenticated
 WITH CHECK(bucket_id='forge-profile-media' AND (storage.foldername(name))[1]=auth.uid()::text);
CREATE POLICY forge_profile_owner_select ON storage.objects FOR SELECT TO authenticated
 USING(bucket_id='forge-profile-media' AND (storage.foldername(name))[1]=auth.uid()::text);
CREATE POLICY forge_profile_owner_delete ON storage.objects FOR DELETE TO authenticated
 USING(bucket_id='forge-profile-media' AND (storage.foldername(name))[1]=auth.uid()::text);
