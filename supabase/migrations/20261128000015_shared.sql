-- CONFLUMIX migration 20261128000015: shared
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Saved items, reviews, append-only activity journal, moderation and idempotency keys.

CREATE TABLE IF NOT EXISTS app.saved_item (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id             uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    product_listing_id  uuid REFERENCES app.product_listing(id) ON DELETE CASCADE,
    reuse_listing_id    uuid REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
    saved_at            timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_saved_item_one CHECK (num_nonnulls(product_listing_id, reuse_listing_id) = 1)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_saved_product ON app.saved_item (user_id, product_listing_id) WHERE product_listing_id IS NOT NULL;
CREATE UNIQUE INDEX IF NOT EXISTS uq_saved_reuse ON app.saved_item (user_id, reuse_listing_id) WHERE reuse_listing_id IS NOT NULL;

CREATE TABLE IF NOT EXISTS app.review (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    author_user_id          uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    subject_user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    mode                    text NOT NULL,
    sales_order_id          uuid REFERENCES app.sales_order(id) ON DELETE SET NULL,
    reuse_transaction_id    uuid REFERENCES app.reuse_transaction(id) ON DELETE SET NULL,
    task_id                 uuid REFERENCES app.task(id) ON DELETE SET NULL,
    donation_handover_id    uuid REFERENCES app.donation_handover(id) ON DELETE SET NULL,
    rating                  smallint NOT NULL,
    comment                 text,
    status                  text NOT NULL DEFAULT 'pending',
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_review_mode CHECK (mode IN ('trove','reuse','forge','haven')),
    CONSTRAINT ck_review_rating CHECK (rating BETWEEN 1 AND 5),
    CONSTRAINT ck_review_status CHECK (status IN ('pending','published','hidden','removed')),
    CONSTRAINT ck_review_one_context CHECK (num_nonnulls(sales_order_id, reuse_transaction_id, task_id, donation_handover_id) = 1)
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_review_author_context
    ON app.review (author_user_id, COALESCE(sales_order_id, reuse_transaction_id, task_id, donation_handover_id));
COMMENT ON TABLE app.review IS 'Shared review with per-mode context FK. Eligibility (completed interaction) is enforced by the backend per DEC-009.';

CREATE TABLE IF NOT EXISTS app.activity_record (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    actor_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    action          text NOT NULL,
    entity_type     text NOT NULL,
    entity_id       uuid,
    before_state    jsonb,
    after_state     jsonb,
    reason          text,
    correlation_id  text,
    created_at      timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX IF NOT EXISTS idx_activity_entity ON app.activity_record (entity_type, entity_id, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_activity_actor ON app.activity_record (actor_user_id, created_at DESC);
CREATE INDEX IF NOT EXISTS idx_activity_created ON app.activity_record (created_at DESC);
COMMENT ON TABLE app.activity_record IS 'Append-only business audit journal. Distinct from ephemeral application logs; no UPDATE/DELETE grants to the application role.';

CREATE TABLE IF NOT EXISTS app.moderation_record (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    target_type         text NOT NULL,
    target_id           uuid NOT NULL,
    reporter_user_id    uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    reason              text NOT NULL,
    status              text NOT NULL DEFAULT 'open',
    moderator_user_id   uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
    decision            text,
    decision_notes      text,
    decided_at          timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_moderation_target CHECK (target_type IN ('user','product_listing','reuse_listing','task','donation_resource','donation_need','review','organization')),
    CONSTRAINT ck_moderation_status CHECK (status IN ('open','under_review','resolved','dismissed'))
);
CREATE INDEX IF NOT EXISTS idx_moderation_status ON app.moderation_record (status, created_at);
CREATE INDEX IF NOT EXISTS idx_moderation_target ON app.moderation_record (target_type, target_id);

CREATE TABLE IF NOT EXISTS app.idempotency_key (
    id              uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id         uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    idempotency_key text NOT NULL,
    endpoint        text NOT NULL,
    request_hash    text,
    response_status integer,
    response_body   jsonb,
    created_at      timestamptz NOT NULL DEFAULT now(),
    expires_at      timestamptz,
    CONSTRAINT uq_idempotency_user_key UNIQUE (user_id, idempotency_key)
);
CREATE INDEX IF NOT EXISTS idx_idempotency_expiry ON app.idempotency_key (expires_at) WHERE expires_at IS NOT NULL;
