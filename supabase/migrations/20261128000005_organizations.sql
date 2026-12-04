-- CONFLUMIX migration 20261128000005: organizations
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Organization records and active membership. Verification remains manual/simulated.

CREATE TABLE IF NOT EXISTS app.organization (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    name                    text NOT NULL,
    slug                    text NOT NULL,
    organization_type       text,
    description             text,
    registration_reference  text,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    contact_email           text,
    contact_phone           text,
    verification_status     text NOT NULL DEFAULT 'unverified',
    verified_by             uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    verified_at             timestamptz,
    created_by              uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_organization_slug UNIQUE (slug),
    CONSTRAINT ck_organization_type CHECK (organization_type IS NULL OR organization_type IN ('ngo','non_profit','community_center','welfare_shelter','other')),
    CONSTRAINT ck_organization_verif CHECK (verification_status IN ('unverified','pending','verified','rejected','suspended'))
);
COMMENT ON TABLE app.organization IS 'Eligible welfare/community organization. Verification is manual/simulated and never implies legal charity certification or government registration.';

CREATE TABLE IF NOT EXISTS app.organization_member (
    organization_id uuid NOT NULL REFERENCES app.organization(id) ON DELETE CASCADE,
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    role            text NOT NULL,
    status          text NOT NULL DEFAULT 'active',
    joined_at       timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (organization_id, user_id),
    CONSTRAINT ck_org_member_role CHECK (role IN ('owner','manager','representative','viewer')),
    CONSTRAINT ck_org_member_status CHECK (status IN ('invited','active','suspended','removed'))
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_org_one_active_owner
    ON app.organization_member (organization_id)
    WHERE role = 'owner' AND status = 'active';
COMMENT ON TABLE app.organization_member IS 'Authorized organization representatives. Server authorization must resolve needs/claims through active membership.';
