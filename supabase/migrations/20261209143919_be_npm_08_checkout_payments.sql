-- BE-NPM-08: retain TROVE order/payment history and sandbox attempt identities.
-- The app schema remains private; only the ASP.NET runtime login gets these new tables.

ALTER TABLE app.sales_order
  ADD COLUMN payment_method text,
  ADD COLUMN checkout_key uuid,
  ADD COLUMN checkout_digest text,
  ADD COLUMN buyer_contact_snapshot text,
  ADD COLUMN delivery_address_snapshot text,
  ADD COLUMN store_name_snapshot text,
  ADD COLUMN reservation_expires_at timestamptz,
  ADD COLUMN inventory_restored_at timestamptz,
  ADD COLUMN offline_settled_at timestamptz,
  ADD COLUMN offline_settled_by uuid REFERENCES app.app_user(id) ON DELETE SET NULL;

ALTER TABLE app.sales_order DROP CONSTRAINT ck_sales_order_payment;
ALTER TABLE app.sales_order ADD CONSTRAINT ck_sales_order_payment
  CHECK (payment_state IN ('not_collected','demo_selection_only','pending_sandbox',
    'sandbox_confirmed','sandbox_failed','sandbox_cancelled','sandbox_expired',
    'offline_recorded','reconciliation_required'));
ALTER TABLE app.sales_order ADD CONSTRAINT ck_sales_order_payment_method
  CHECK (payment_method IS NULL OR payment_method IN ('cod','safepay_sandbox'));
ALTER TABLE app.sales_order ADD CONSTRAINT ck_sales_order_checkout_digest
  CHECK (checkout_digest IS NULL OR length(checkout_digest) = 64);
CREATE UNIQUE INDEX uq_sales_order_checkout_key
  ON app.sales_order (buyer_user_id, checkout_key) WHERE checkout_key IS NOT NULL;
CREATE INDEX ix_sales_order_pending_reservation
  ON app.sales_order (reservation_expires_at, id)
  WHERE payment_state = 'pending_sandbox' AND inventory_restored_at IS NULL;

CREATE TABLE app.payment (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  mode text NOT NULL,
  subject_type text NOT NULL,
  subject_id uuid NOT NULL,
  payer_user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
  method text NOT NULL,
  state text NOT NULL,
  amount_minor bigint NOT NULL,
  currency char(3) NOT NULL DEFAULT 'PKR',
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT uq_payment_subject UNIQUE (subject_type,subject_id),
  CONSTRAINT ck_payment_current_scope CHECK (mode='trove' AND subject_type='trove_order'),
  CONSTRAINT ck_payment_method CHECK (method IN ('cod','safepay_sandbox')),
  CONSTRAINT ck_payment_state CHECK (state IN ('not_collected','pending_sandbox',
    'sandbox_confirmed','sandbox_failed','sandbox_cancelled','sandbox_expired',
    'offline_recorded','reconciliation_required')),
  CONSTRAINT ck_payment_amount CHECK (amount_minor>0 AND currency='PKR')
);
CREATE INDEX ix_payment_payer ON app.payment (payer_user_id,created_at DESC);

CREATE TABLE app.payment_attempt (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  payment_id uuid NOT NULL REFERENCES app.payment(id) ON DELETE RESTRICT,
  order_id uuid NOT NULL REFERENCES app.sales_order(id) ON DELETE RESTRICT,
  provider text NOT NULL DEFAULT 'safepay',
  environment text NOT NULL DEFAULT 'sandbox',
  state text NOT NULL DEFAULT 'initializing',
  amount_minor bigint NOT NULL,
  currency char(3) NOT NULL DEFAULT 'PKR',
  tracker_token text,
  started_at timestamptz NOT NULL DEFAULT now(),
  expires_at timestamptz,
  verified_at timestamptz,
  failure_code text,
  CONSTRAINT ck_payment_attempt_provider CHECK (provider = 'safepay' AND environment = 'sandbox'),
  CONSTRAINT ck_payment_attempt_state CHECK (state IN ('initializing','pending','confirmed','failed','cancelled','expired','reconciliation_required')),
  CONSTRAINT ck_payment_attempt_money CHECK (amount_minor > 0 AND currency = 'PKR'),
  CONSTRAINT uq_payment_attempt_tracker UNIQUE (tracker_token)
);
CREATE INDEX ix_payment_attempt_order ON app.payment_attempt (order_id, started_at DESC);
CREATE UNIQUE INDEX uq_payment_attempt_open_order ON app.payment_attempt (order_id)
  WHERE state IN ('initializing','pending');

CREATE TABLE app.payment_provider_event (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  provider text NOT NULL DEFAULT 'safepay',
  event_token text NOT NULL,
  attempt_id uuid REFERENCES app.payment_attempt(id) ON DELETE SET NULL,
  event_type text NOT NULL,
  tracker_token text,
  payload jsonb NOT NULL,
  received_at timestamptz NOT NULL DEFAULT now(),
  processed_at timestamptz,
  processing_state text NOT NULL DEFAULT 'received',
  CONSTRAINT uq_payment_provider_event UNIQUE (provider,event_token),
  CONSTRAINT ck_payment_provider_event_state CHECK (processing_state IN ('received','processed','ignored','reconciliation_required')),
  CONSTRAINT ck_payment_provider_event_provider CHECK (provider = 'safepay')
);
CREATE INDEX ix_payment_provider_event_attempt ON app.payment_provider_event (attempt_id, received_at DESC);

REVOKE ALL ON app.payment, app.payment_attempt, app.payment_provider_event FROM PUBLIC, anon, authenticated, service_role, conflumix_app;
GRANT SELECT, INSERT, UPDATE ON app.payment, app.payment_attempt, app.payment_provider_event TO conflumix_api_login;
COMMENT ON TABLE app.payment IS 'Private mode-aware payment record. Only TROVE order payments are enabled in BE-NPM-08; other modes require separately approved eligibility.';
COMMENT ON TABLE app.payment_attempt IS 'Sandbox-only Safepay attempt; tracker and amount are verified server-side. No payment instrument data is stored.';
COMMENT ON TABLE app.payment_provider_event IS 'Verified Safepay webhook evidence and identity for durable deduplication; private API access only.';
COMMENT ON TABLE app.sales_order IS 'TROVE single-store order with immutable item snapshots; payment and fulfillment states remain distinct.';
