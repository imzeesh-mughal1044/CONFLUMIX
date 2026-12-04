-- CONFLUMIX migration 20261128000006: verification
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Verification request/document tables. The organization_id FK is added here after
-- app.organization exists, preserving the intended deferred dependency. Constraint
-- creation is guarded so partial re-runs do not fail on a duplicate FK name.

CREATE TABLE IF NOT EXISTS app.verification_request (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    subject_user_id     uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    organization_id     uuid,
    verification_type   text NOT NULL,
    status              text NOT NULL DEFAULT 'pending',
    submitted_at        timestamptz NOT NULL DEFAULT now(),
    reviewed_by         uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    reviewed_at         timestamptz,
    decision_reason     text,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_verif_type CHECK (verification_type IN ('seller_identity','business','organization')),
    CONSTRAINT ck_verif_status CHECK (status IN ('pending','under_review','approved','rejected','requires_changes','cancelled')),
    CONSTRAINT ck_verif_subject CHECK (subject_user_id IS NOT NULL OR organization_id IS NOT NULL)
);
CREATE INDEX IF NOT EXISTS idx_verif_status ON app.verification_request (status, submitted_at);
COMMENT ON TABLE app.verification_request IS 'Manual/simulated verification workflow. Never implies government or legal certification. organization_id FK is added after app.organization is created.';

CREATE TABLE IF NOT EXISTS app.verification_document (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    verification_request_id uuid NOT NULL REFERENCES app.verification_request(id) ON DELETE CASCADE,
    asset_id                uuid NOT NULL REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
    document_type           text NOT NULL,
    created_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_verif_doc UNIQUE (verification_request_id, asset_id)
);

DO $fk$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'fk_verif_organization'
          AND conrelid = 'app.verification_request'::regclass
    ) THEN
        ALTER TABLE app.verification_request
            ADD CONSTRAINT fk_verif_organization
            FOREIGN KEY (organization_id) REFERENCES app.organization(id) ON DELETE SET NULL;
    END IF;
END
$fk$;
