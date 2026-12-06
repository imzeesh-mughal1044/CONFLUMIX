-- BE-NPM-01: one private, versioned onboarding draft per authenticated app user.
-- Apply with the approved migrator only after reviewing the target's migration history.
-- The app schema remains outside the Supabase Data API; no anon/authenticated grants.

CREATE TABLE app.seller_onboarding_draft (
    id                   uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id              uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    intent               text NOT NULL,
    current_step         smallint NOT NULL DEFAULT 0,
    data                 jsonb NOT NULL DEFAULT '{}'::jsonb,
    cnic_front_asset_id  uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    cnic_back_asset_id   uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    status               text NOT NULL DEFAULT 'draft',
    version              integer NOT NULL DEFAULT 1,
    created_at           timestamptz NOT NULL DEFAULT now(),
    updated_at           timestamptz NOT NULL DEFAULT now(),
    submitted_at         timestamptz,
    CONSTRAINT uq_seller_onboarding_draft_user UNIQUE (user_id),
    CONSTRAINT ck_seller_draft_intent CHECK (intent IN ('trove', 'reuse', 'both')),
    CONSTRAINT ck_seller_draft_step CHECK (current_step BETWEEN 0 AND 3),
    CONSTRAINT ck_seller_draft_data CHECK (jsonb_typeof(data) = 'object' AND length(data::text) <= 32768),
    CONSTRAINT ck_seller_draft_status CHECK (status IN ('draft', 'submitted')),
    CONSTRAINT ck_seller_draft_version CHECK (version > 0),
    CONSTRAINT ck_seller_draft_submitted CHECK ((status = 'submitted') = (submitted_at IS NOT NULL))
);

CREATE INDEX idx_seller_draft_front_asset ON app.seller_onboarding_draft (cnic_front_asset_id)
    WHERE cnic_front_asset_id IS NOT NULL;
CREATE INDEX idx_seller_draft_back_asset ON app.seller_onboarding_draft (cnic_back_asset_id)
    WHERE cnic_back_asset_id IS NOT NULL;

-- An existing non-deferrable unique order prevents safe swaps when all 30 slots are occupied.
-- This preserves uniqueness while allowing an authorized transaction to defer the check.
ALTER TABLE app.shop_section DROP CONSTRAINT uq_shop_section_order;
ALTER TABLE app.shop_section ADD CONSTRAINT uq_shop_section_order
    UNIQUE (store_id, sort_order) DEFERRABLE INITIALLY IMMEDIATE;

GRANT SELECT, INSERT, UPDATE ON app.seller_onboarding_draft TO conflumix_app;
REVOKE ALL ON app.seller_onboarding_draft FROM PUBLIC, anon, authenticated;

COMMENT ON TABLE app.seller_onboarding_draft IS
    'Private seller intent and allowlisted partial setup; no raw images, tokens or client authorization flags.';
