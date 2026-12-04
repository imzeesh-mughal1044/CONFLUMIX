-- CONFLUMIX migration 20261128000014: haven
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- HAVEN resources, needs, claims, allocations, matches, handovers and impact records.
-- Sponsorship/payment/escrow are not introduced.

CREATE TABLE IF NOT EXISTS app.donation_resource (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    donor_user_id           uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    donor_organization_id   uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    item_id                 uuid REFERENCES app.item(id) ON DELETE SET NULL,
    category_id             uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title                   text NOT NULL,
    slug                    text NOT NULL,
    description             text NOT NULL,
    condition               text NOT NULL,
    total_quantity          numeric(12,3) NOT NULL,
    available_quantity      numeric(12,3) NOT NULL,
    unit                    text NOT NULL DEFAULT 'unit',
    donor_type              text NOT NULL,
    urgency                 text NOT NULL DEFAULT 'standard',
    is_surplus              boolean NOT NULL DEFAULT false,
    resale_locked           boolean NOT NULL DEFAULT false,
    availability            text NOT NULL DEFAULT 'available',
    handover_method         text,
    availability_window     text,
    handover_instructions   text,
    handling_constraints    text,
    attributes              jsonb NOT NULL DEFAULT '{}'::jsonb,
    status                  text NOT NULL DEFAULT 'draft',
    published_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_donation_condition CHECK (condition IN ('brand_new_surplus','like_new','good_functional','minor_repair_needed')),
    CONSTRAINT ck_donation_donor_type CHECK (donor_type IN ('individual','business','organization')),
    CONSTRAINT ck_donation_urgency CHECK (urgency IN ('priority','standard','none')),
    CONSTRAINT ck_donation_availability CHECK (availability IN ('available','limited','unavailable')),
    CONSTRAINT ck_donation_status CHECK (status IN ('draft','pending_review','active','claim_requested','reserved','handover_completed','archived','rejected','cancelled')),
    CONSTRAINT ck_donation_qty CHECK (total_quantity > 0 AND available_quantity >= 0 AND available_quantity <= total_quantity),
    CONSTRAINT ck_donation_attributes_object CHECK (jsonb_typeof(attributes) = 'object'),
    CONSTRAINT uq_donation_donor_slug UNIQUE (donor_user_id, slug)
);
CREATE INDEX IF NOT EXISTS idx_donation_resource_status ON app.donation_resource (status, published_at DESC);
CREATE INDEX IF NOT EXISTS idx_donation_resource_category ON app.donation_resource (category_id, status);
CREATE INDEX IF NOT EXISTS idx_donation_resource_locality ON app.donation_resource (locality_id, status);
CREATE INDEX IF NOT EXISTS idx_donation_resource_urgency ON app.donation_resource (urgency, status) WHERE status = 'active';
CREATE INDEX IF NOT EXISTS idx_donation_resource_title_trgm ON app.donation_resource USING gin (title gin_trgm_ops);
COMMENT ON TABLE app.donation_resource IS 'HAVEN donation listing. Available quantity is authoritative for claim/allocation concurrency; status and availability are separate.';

CREATE TABLE IF NOT EXISTS app.donation_media (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id     uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE CASCADE,
    asset_id        uuid NOT NULL REFERENCES app.uploaded_asset(id) ON DELETE RESTRICT,
    sort_order      integer NOT NULL DEFAULT 0,
    is_primary      boolean NOT NULL DEFAULT false,
    created_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_donation_media_asset UNIQUE (resource_id, asset_id)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_donation_media_primary ON app.donation_media (resource_id) WHERE is_primary;

CREATE TABLE IF NOT EXISTS app.donation_need (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    requester_user_id       uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    organization_id         uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    category_id             uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    title                   text NOT NULL,
    description             text NOT NULL,
    intended_use            text NOT NULL,
    quantity_required       numeric(12,3) NOT NULL,
    quantity_fulfilled      numeric(12,3) NOT NULL DEFAULT 0,
    unit                    text NOT NULL,
    urgency                 text NOT NULL DEFAULT 'standard',
    needed_by               date,
    urgency_context         text,
    handover_requirement    text,
    handling_constraints    text,
    attributes              jsonb NOT NULL DEFAULT '{}'::jsonb,
    status                  text NOT NULL DEFAULT 'proposed',
    approved_by             uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    approved_at             timestamptz,
    published_at            timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_need_urgency CHECK (urgency IN ('urgent','standard')),
    CONSTRAINT ck_need_status CHECK (status IN ('proposed','approved','matched','allocated','fulfilled','closed','rejected')),
    CONSTRAINT ck_need_qty CHECK (quantity_required > 0 AND quantity_fulfilled >= 0 AND quantity_fulfilled <= quantity_required),
    CONSTRAINT ck_need_attributes_object CHECK (jsonb_typeof(attributes) = 'object')
);
CREATE INDEX IF NOT EXISTS idx_donation_need_status ON app.donation_need (status, urgency, needed_by);
CREATE INDEX IF NOT EXISTS idx_donation_need_category ON app.donation_need (category_id, status);
CREATE INDEX IF NOT EXISTS idx_donation_need_locality ON app.donation_need (locality_id, status);
COMMENT ON TABLE app.donation_need IS 'HAVEN resource need. Proposed, approved, matched, allocated and fulfilled remain distinct states; approval never implies fulfilment.';

CREATE TABLE IF NOT EXISTS app.donation_claim (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id             uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
    claimant_user_id        uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    organization_id         uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    requested_quantity      numeric(12,3) NOT NULL,
    intended_use            text NOT NULL,
    supporting_information  text,
    handover_preference     text,
    handover_notes          text,
    status                  text NOT NULL DEFAULT 'pending',
    review_flag             text,
    decided_by              uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    decision_reason         text,
    decided_at              timestamptz,
    version                 integer NOT NULL DEFAULT 1,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_claim_status CHECK (status IN ('pending','approved','rejected','withdrawn','cancelled','completed')),
    CONSTRAINT ck_claim_qty CHECK (requested_quantity > 0)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_claim_one_pending_per_user_resource
    ON app.donation_claim (resource_id, claimant_user_id)
    WHERE status = 'pending';
CREATE INDEX IF NOT EXISTS idx_claim_resource_status ON app.donation_claim (resource_id, status);
CREATE INDEX IF NOT EXISTS idx_claim_claimant ON app.donation_claim (claimant_user_id, status);
COMMENT ON TABLE app.donation_claim IS 'Receiver claim. One pending claim per user per resource prevents duplicate/conflicting submissions.';

CREATE TABLE IF NOT EXISTS app.donation_claim_event (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    claim_id        uuid NOT NULL REFERENCES app.donation_claim(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_claim_event_claim ON app.donation_claim_event (claim_id, occurred_at);

CREATE TABLE IF NOT EXISTS app.donation_allocation (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id     uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
    claim_id        uuid NOT NULL REFERENCES app.donation_claim(id) ON DELETE RESTRICT,
    need_id         uuid REFERENCES app.donation_need(id) ON DELETE SET NULL,
    quantity        numeric(12,3) NOT NULL,
    status          text NOT NULL DEFAULT 'reserved',
    allocated_by    uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    allocated_at    timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_allocation_qty CHECK (quantity > 0),
    CONSTRAINT ck_allocation_status CHECK (status IN ('reserved','handed_over','cancelled'))
);
CREATE INDEX IF NOT EXISTS idx_allocation_resource ON app.donation_allocation (resource_id, status);
CREATE INDEX IF NOT EXISTS idx_allocation_need ON app.donation_allocation (need_id, status);
COMMENT ON TABLE app.donation_allocation IS 'Partial/full quantity allocation. The backend must lock/conditionally update available_quantity in the same transaction.';

CREATE TABLE IF NOT EXISTS app.donation_match (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    need_id                 uuid NOT NULL REFERENCES app.donation_need(id) ON DELETE CASCADE,
    resource_id             uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE CASCADE,
    category_compatibility  text NOT NULL,
    quantity_coverage       text NOT NULL,
    locality_compatibility  text NOT NULL,
    handover_compatibility  text NOT NULL,
    potential_quantity      numeric(12,3),
    remaining_quantity      numeric(12,3),
    explanation             text NOT NULL,
    review_notes            jsonb NOT NULL DEFAULT '[]'::jsonb,
    created_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_match_category CHECK (category_compatibility IN ('compatible','requires_review','incompatible','unknown')),
    CONSTRAINT ck_match_quantity CHECK (quantity_coverage IN ('full','partial','insufficient')),
    CONSTRAINT ck_match_locality CHECK (locality_compatibility IN ('compatible','requires_review','incompatible','unknown')),
    CONSTRAINT ck_match_handover CHECK (handover_compatibility IN ('compatible','requires_review','incompatible','unknown')),
    CONSTRAINT uq_match_need_resource UNIQUE (need_id, resource_id)
);
COMMENT ON TABLE app.donation_match IS 'Optional persisted urgency/cause match suggestion with explanation. Deterministic rules only; never guarantees fulfilment.';

CREATE TABLE IF NOT EXISTS app.donation_handover (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    resource_id             uuid NOT NULL REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
    claim_id                uuid NOT NULL REFERENCES app.donation_claim(id) ON DELETE RESTRICT,
    allocation_id           uuid REFERENCES app.donation_allocation(id) ON DELETE SET NULL,
    donor_user_id           uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    receiver_user_id        uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    organization_id         uuid REFERENCES app.organization(id) ON DELETE SET NULL,
    locality_id             uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
    quantity                numeric(12,3) NOT NULL,
    method                  text NOT NULL,
    location_guidance       text,
    availability_window     text,
    instructions            text,
    status                  text NOT NULL DEFAULT 'pending_scheduling',
    proposed_at             timestamptz,
    confirmed_at            timestamptz,
    confirmation_method     text NOT NULL DEFAULT 'none',
    confirmation_code_hash  text,
    completed_at            timestamptz,
    issue_summary           text,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_donation_handover_qty CHECK (quantity > 0),
    CONSTRAINT ck_donation_handover_status CHECK (status IN ('pending_scheduling','time_proposed','time_confirmed','ready','awaiting_confirmation','completed','issue_reported','cancelled')),
    CONSTRAINT ck_donation_handover_confirmation CHECK (confirmation_method IN ('none','code','qr'))
);
CREATE INDEX IF NOT EXISTS idx_donation_handover_status ON app.donation_handover (status, created_at);
COMMENT ON TABLE app.donation_handover IS 'Physical handover coordination and confirmation. Completion is distinct from approval/allocation.';

CREATE TABLE IF NOT EXISTS app.donation_handover_event (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    handover_id     uuid NOT NULL REFERENCES app.donation_handover(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_donation_handover_event ON app.donation_handover_event (handover_id, occurred_at);

CREATE TABLE IF NOT EXISTS app.donation_impact_record (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    handover_id     uuid NOT NULL REFERENCES app.donation_handover(id) ON DELETE CASCADE,
    recorded_by     uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    recorded_at     timestamptz NOT NULL DEFAULT now(),
    notes           text,
    CONSTRAINT uq_impact_handover UNIQUE (handover_id)
);

CREATE TABLE IF NOT EXISTS app.donation_impact_metric (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    impact_record_id    uuid NOT NULL REFERENCES app.donation_impact_record(id) ON DELETE CASCADE,
    metric_key          text NOT NULL,
    metric_kind         text NOT NULL,
    numeric_value       numeric(16,3) NOT NULL,
    unit                text NOT NULL,
    assumptions         text,
    CONSTRAINT ck_impact_kind CHECK (metric_kind IN ('recorded','estimated')),
    CONSTRAINT ck_impact_assumptions CHECK (metric_kind <> 'estimated' OR assumptions IS NOT NULL),
    CONSTRAINT uq_impact_metric UNIQUE (impact_record_id, metric_key)
);
COMMENT ON TABLE app.donation_impact_metric IS 'Recorded counts and estimates are explicitly separated; estimates require documented assumptions.';
