-- CONFLUMIX migration 20261128000012: relay_workflow
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Negotiation, offer, reservation, transaction, inspection and handover remain distinct.

CREATE TABLE IF NOT EXISTS app.reuse_negotiation (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    buyer_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    seller_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    status          text NOT NULL DEFAULT 'open',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_negotiation_status CHECK (status IN ('open','accepted','rejected','withdrawn','expired','cancelled')),
    CONSTRAINT ck_negotiation_parties CHECK (buyer_user_id <> seller_user_id)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_negotiation_open_pair
    ON app.reuse_negotiation (listing_id, buyer_user_id)
    WHERE status = 'open';
COMMENT ON TABLE app.reuse_negotiation IS 'One negotiation thread per buyer/listing while open. Agreement is not purchase, reservation or handover.';

CREATE TABLE IF NOT EXISTS app.reuse_offer (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    negotiation_id  uuid NOT NULL REFERENCES app.reuse_negotiation(id) ON DELETE CASCADE,
    sequence        integer NOT NULL,
    actor_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    actor_role      text NOT NULL,
    kind            text NOT NULL,
    amount          numeric(14,2) NOT NULL,
    currency        char(3) NOT NULL DEFAULT 'PKR',
    message         text,
    status          text NOT NULL DEFAULT 'pending',
    created_at      timestamptz NOT NULL DEFAULT now(),
    responded_at    timestamptz,
    CONSTRAINT ck_offer_sequence CHECK (sequence > 0),
    CONSTRAINT ck_offer_actor_role CHECK (actor_role IN ('buyer','seller')),
    CONSTRAINT ck_offer_kind CHECK (kind IN ('offer','counteroffer')),
    CONSTRAINT ck_offer_amount CHECK (amount > 0),
    CONSTRAINT ck_offer_status CHECK (status IN ('pending','accepted','rejected','countered','withdrawn','expired')),
    CONSTRAINT uq_offer_sequence UNIQUE (negotiation_id, sequence)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_offer_one_pending
    ON app.reuse_offer (negotiation_id)
    WHERE status = 'pending';
CREATE INDEX IF NOT EXISTS idx_offer_negotiation ON app.reuse_offer (negotiation_id, sequence);

CREATE TABLE IF NOT EXISTS app.reuse_reservation (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    offer_id        uuid NOT NULL REFERENCES app.reuse_offer(id) ON DELETE RESTRICT,
    holder_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    seller_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    status          text NOT NULL DEFAULT 'active',
    expires_at      timestamptz NOT NULL,
    created_at      timestamptz NOT NULL DEFAULT now(),
    released_at     timestamptz,
    release_reason  text,
    version         integer NOT NULL DEFAULT 1,
    CONSTRAINT uq_reservation_offer UNIQUE (offer_id),
    CONSTRAINT ck_reservation_status CHECK (status IN ('active','completed','expired','cancelled','released')),
    CONSTRAINT ck_reservation_expiry CHECK (expires_at > created_at),
    CONSTRAINT ck_reservation_version CHECK (version > 0)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_reservation_one_active_per_listing
    ON app.reuse_reservation (listing_id)
    WHERE status = 'active';
COMMENT ON TABLE app.reuse_reservation IS 'Auto-expiring reservation created atomically on offer acceptance. Partial unique index prevents conflicting active reservations.';

CREATE TABLE IF NOT EXISTS app.reuse_transaction (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    reference       text NOT NULL,
    listing_id      uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    reservation_id  uuid REFERENCES app.reuse_reservation(id) ON DELETE RESTRICT,
    offer_id        uuid REFERENCES app.reuse_offer(id) ON DELETE RESTRICT,
    buyer_user_id   uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    seller_user_id  uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    agreed_price    numeric(14,2) NOT NULL,
    currency        char(3) NOT NULL DEFAULT 'PKR',
    status          text NOT NULL DEFAULT 'pending',
    payment_state   text NOT NULL DEFAULT 'not_collected',
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    completed_at    timestamptz,
    CONSTRAINT uq_reuse_transaction_reference UNIQUE (reference),
    CONSTRAINT uq_reuse_transaction_reservation UNIQUE (reservation_id),
    CONSTRAINT uq_reuse_transaction_offer UNIQUE (offer_id),
    CONSTRAINT ck_reuse_transaction_status CHECK (status IN ('pending','agreed','purchased','handover_scheduled','completed','cancelled','failed')),
    CONSTRAINT ck_reuse_transaction_payment CHECK (payment_state IN ('not_collected','demo_selection_only')),
    CONSTRAINT ck_reuse_transaction_price CHECK (agreed_price >= 0)
);
CREATE INDEX IF NOT EXISTS idx_reuse_transaction_buyer ON app.reuse_transaction (buyer_user_id, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_reuse_transaction_seller ON app.reuse_transaction (seller_user_id, created_at DESC);
COMMENT ON TABLE app.reuse_transaction IS 'Agreement/purchase record separate from negotiation, reservation and physical handover.';

CREATE TABLE IF NOT EXISTS app.reuse_inspection (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    transaction_id  uuid NOT NULL REFERENCES app.reuse_transaction(id) ON DELETE CASCADE,
    category_id     uuid REFERENCES ref.category(id) ON DELETE SET NULL,
    status          text NOT NULL DEFAULT 'pending',
    completed_at    timestamptz,
    created_at      timestamptz NOT NULL DEFAULT now(),
    updated_at      timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_reuse_inspection_transaction UNIQUE (transaction_id),
    CONSTRAINT ck_reuse_inspection_status CHECK (status IN ('pending','in_progress','completed','waived'))
);

CREATE TABLE IF NOT EXISTS app.reuse_inspection_item (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    inspection_id   uuid NOT NULL REFERENCES app.reuse_inspection(id) ON DELETE CASCADE,
    label           text NOT NULL,
    is_checked      boolean NOT NULL DEFAULT false,
    notes           text,
    sort_order      integer NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS app.reuse_handover (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    transaction_id          uuid NOT NULL REFERENCES app.reuse_transaction(id) ON DELETE CASCADE,
    method                  text NOT NULL,
    scheduled_window        text,
    location_guidance       text,
    status                  text NOT NULL DEFAULT 'pending_scheduling',
    buyer_confirmed_at      timestamptz,
    seller_confirmed_at     timestamptz,
    confirmation_code_hash  text,
    completed_at            timestamptz,
    issue_summary           text,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT uq_reuse_handover_transaction UNIQUE (transaction_id),
    CONSTRAINT ck_reuse_handover_status CHECK (status IN ('pending_scheduling','time_proposed','time_confirmed','ready','awaiting_confirmation','completed','issue_reported','cancelled'))
);

CREATE TABLE IF NOT EXISTS app.reuse_handover_event (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    handover_id     uuid NOT NULL REFERENCES app.reuse_handover(id) ON DELETE CASCADE,
    from_status     text,
    to_status       text NOT NULL,
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    detail          text,
    occurred_at     timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_reuse_handover_event ON app.reuse_handover_event (handover_id, occurred_at);
