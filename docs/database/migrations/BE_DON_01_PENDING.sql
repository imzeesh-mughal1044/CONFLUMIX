-- Historical reviewed candidate, approved and applied as 20261218054915. Do not reapply.
-- Canonical migration: supabase/migrations/20261218054915_haven_organization_profiles.sql
-- Additive: preserve organization verification, membership and existing marketplace records.
BEGIN;
ALTER TABLE app.organization ADD CONSTRAINT uq_haven_org_creator UNIQUE (id,created_by);
CREATE TABLE app.haven_organization_profile (
    organization_id uuid PRIMARY KEY,
    owner_user_id uuid NOT NULL UNIQUE REFERENCES app.app_user(id) ON DELETE RESTRICT,
    data jsonb NOT NULL CHECK (jsonb_typeof(data)='object' AND octet_length(data::text)<=24000),
    version integer NOT NULL DEFAULT 1 CHECK (version>0),
    completed_at timestamptz,
    updated_at timestamptz NOT NULL DEFAULT now(),
    FOREIGN KEY (organization_id,owner_user_id) REFERENCES app.organization(id,created_by) ON DELETE RESTRICT,
    CHECK (completed_at IS NULL OR (
      data ?& ARRAY['name','organizationType','mission','description','email','phone','address','city','operationalArea','representative','designation','beneficiaryGroups']
      AND nullif(btrim(data->>'name'),'') IS NOT NULL
      AND data->>'organizationType' IN ('ngo','non_profit','community_center','welfare_shelter','other')
      AND nullif(btrim(data->>'mission'),'') IS NOT NULL AND nullif(btrim(data->>'description'),'') IS NOT NULL
      AND nullif(btrim(data->>'email'),'') IS NOT NULL AND nullif(btrim(data->>'phone'),'') IS NOT NULL
      AND nullif(btrim(data->>'address'),'') IS NOT NULL AND nullif(btrim(data->>'city'),'') IS NOT NULL
      AND nullif(btrim(data->>'operationalArea'),'') IS NOT NULL AND nullif(btrim(data->>'representative'),'') IS NOT NULL
      AND nullif(btrim(data->>'designation'),'') IS NOT NULL
      AND jsonb_typeof(data->'beneficiaryGroups')='array' AND jsonb_array_length(data->'beneficiaryGroups')>0))
);
COMMENT ON TABLE app.haven_organization_profile IS 'Private owner-scoped onboarding; completion is information availability, never verified authenticity. One onboarding profile per account.';
CREATE TABLE app.haven_organization_document (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    organization_id uuid NOT NULL REFERENCES app.haven_organization_profile(organization_id) ON DELETE RESTRICT,
    kind text NOT NULL CHECK (kind IN ('logo','registration','activity_evidence','other')),
    object_path text NOT NULL UNIQUE CHECK (object_path ~ '^[0-9a-f-]{36}/[0-9a-f-]{36}$'),
    name text NOT NULL CHECK (length(name) BETWEEN 1 AND 180),
    mime_type text NOT NULL CHECK (mime_type IN ('image/png','image/jpeg','image/webp','application/pdf')),
    byte_size bigint NOT NULL CHECK (byte_size BETWEEN 1 AND 5242880),
    created_at timestamptz NOT NULL DEFAULT now(),
    deleted_at timestamptz,
    CHECK (kind<>'logo' OR mime_type<>'application/pdf')
);
CREATE INDEX idx_haven_document_org ON app.haven_organization_document(organization_id,created_at) WHERE deleted_at IS NULL;
CREATE UNIQUE INDEX uq_haven_logo ON app.haven_organization_document(organization_id) WHERE kind='logo' AND deleted_at IS NULL;
ALTER TABLE app.haven_organization_profile ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.haven_organization_document ENABLE ROW LEVEL SECURITY;
CREATE POLICY haven_profile_owner ON app.haven_organization_profile TO conflumix_app
    USING (owner_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid)
    WITH CHECK (owner_user_id=nullif(current_setting('app.haven_actor',true),'')::uuid);
CREATE POLICY haven_document_owner ON app.haven_organization_document TO conflumix_app
    USING (EXISTS(SELECT 1 FROM app.haven_organization_profile p WHERE p.organization_id=haven_organization_document.organization_id))
    WITH CHECK (EXISTS(SELECT 1 FROM app.haven_organization_profile p WHERE p.organization_id=haven_organization_document.organization_id));
REVOKE ALL ON app.haven_organization_profile,app.haven_organization_document FROM PUBLIC,anon,authenticated,conflumix_analytics,conflumix_app;
GRANT SELECT,INSERT ON app.haven_organization_profile,app.haven_organization_document TO conflumix_app;
GRANT UPDATE(data,version,completed_at,updated_at) ON app.haven_organization_profile TO conflumix_app;
GRANT UPDATE(deleted_at) ON app.haven_organization_document TO conflumix_app;
-- Server-only uploads/downloads after API ownership checks. No browser Storage policies.
INSERT INTO storage.buckets(id,name,public,file_size_limit,allowed_mime_types)
VALUES('haven-organization-documents','haven-organization-documents',false,5242880,
    ARRAY['image/png','image/jpeg','image/webp','application/pdf']);
COMMIT;
