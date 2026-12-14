-- RELAY commercial purchase records. The app schema stays private and API-owned.
-- TROVE rows remain valid under every widened constraint.

ALTER TABLE app.cart_item ALTER COLUMN listing_id DROP NOT NULL;
ALTER TABLE app.cart_item ADD COLUMN reuse_listing_id uuid REFERENCES app.reuse_listing(id) ON DELETE RESTRICT;
ALTER TABLE app.cart_item ADD CONSTRAINT ck_cart_item_one_marketplace
  CHECK (num_nonnulls(listing_id, reuse_listing_id) = 1 AND (reuse_listing_id IS NULL OR variant_id IS NULL));
CREATE UNIQUE INDEX uq_cart_item_reuse_line ON app.cart_item(cart_id, reuse_listing_id)
  WHERE reuse_listing_id IS NOT NULL;

ALTER TABLE app.reuse_listing DROP CONSTRAINT ck_reuse_quantity;
ALTER TABLE app.reuse_listing ADD CONSTRAINT ck_reuse_quantity CHECK
  (quantity>0 OR (quantity=0 AND status IN ('reserved','sold','removed','expired','transitioned')));

ALTER TABLE app.reuse_reservation ALTER COLUMN offer_id DROP NOT NULL;
ALTER TABLE app.reuse_reservation
  ADD COLUMN source text NOT NULL DEFAULT 'accepted_offer',
  ADD COLUMN agreed_price numeric(14,2),
  ADD COLUMN original_asking_price numeric(14,2),
  ADD COLUMN reserved_quantity integer NOT NULL DEFAULT 1,
  ADD COLUMN renewal_count integer NOT NULL DEFAULT 0,
  ADD COLUMN cancelled_by uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
  ADD COLUMN cancelled_reason text,
  ADD CONSTRAINT ck_reuse_reservation_source CHECK
    ((source='accepted_offer' AND offer_id IS NOT NULL) OR (source='direct' AND offer_id IS NULL)),
  ADD CONSTRAINT ck_reuse_reservation_price CHECK
    (agreed_price IS NULL OR agreed_price>0),
  ADD CONSTRAINT ck_reuse_reservation_quantity CHECK (reserved_quantity>0),
  ADD CONSTRAINT ck_reuse_reservation_renewal CHECK (renewal_count BETWEEN 0 AND 1);
CREATE TABLE app.reuse_reservation_event (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  reservation_id uuid NOT NULL REFERENCES app.reuse_reservation(id) ON DELETE RESTRICT,
  actor_user_id uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
  action text NOT NULL CHECK (action IN ('created','renewed','cancelled','expired','completed')),
  old_expires_at timestamptz,
  new_expires_at timestamptz,
  reason text,
  occurred_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_reuse_reservation_event_order
  ON app.reuse_reservation_event(reservation_id, occurred_at, id);

ALTER TABLE app.reuse_transaction
  ADD COLUMN store_id uuid REFERENCES app.store(id) ON DELETE RESTRICT,
  ADD COLUMN checkout_key uuid,
  ADD COLUMN checkout_digest text,
  ADD COLUMN original_asking_price numeric(14,2),
  ADD COLUMN title_snapshot text,
  ADD COLUMN condition_snapshot text,
  ADD COLUMN quantity integer NOT NULL DEFAULT 1,
  ADD COLUMN delivery_method text,
  ADD COLUMN delivery_charge numeric(14,2) NOT NULL DEFAULT 0,
  ADD COLUMN total numeric(14,2),
  ADD COLUMN payment_method text,
  ADD COLUMN address_snapshot jsonb,
  ADD COLUMN recipient_name_snapshot text,
  ADD COLUMN contact_email_snapshot text,
  ADD COLUMN contact_phone_snapshot text,
  ADD COLUMN processing_min_days_snapshot integer,
  ADD COLUMN processing_max_days_snapshot integer,
  ADD COLUMN transit_min_days_snapshot integer,
  ADD COLUMN transit_max_days_snapshot integer,
  ADD COLUMN original_delivery_from date,
  ADD COLUMN original_delivery_to date,
  ADD COLUMN version integer NOT NULL DEFAULT 1,
  ADD COLUMN cancelled_by uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
  ADD COLUMN cancellation_reason text,
  ADD COLUMN offline_settled_at timestamptz,
  ADD COLUMN inventory_restored_at timestamptz,
  ADD CONSTRAINT ck_reuse_transaction_quantity CHECK (quantity>0),
  ADD CONSTRAINT ck_reuse_transaction_total CHECK
    (total IS NULL OR total=agreed_price*quantity+delivery_charge),
  ADD CONSTRAINT ck_reuse_transaction_version CHECK (version>0),
  ADD CONSTRAINT ck_reuse_transaction_checkout_digest CHECK
    (checkout_digest IS NULL OR length(checkout_digest)=64),
  ADD CONSTRAINT ck_reuse_transaction_delivery_method CHECK
    (delivery_method IS NULL OR delivery_method IN ('seller_delivery','courier','local_collection')),
  ADD CONSTRAINT ck_reuse_transaction_payment_method CHECK
    (payment_method IS NULL OR payment_method IN ('cod','safepay_sandbox','cash_handover'));
CREATE UNIQUE INDEX uq_reuse_transaction_checkout_key
  ON app.reuse_transaction(buyer_user_id,checkout_key) WHERE checkout_key IS NOT NULL;
CREATE INDEX idx_reuse_transaction_store_status
  ON app.reuse_transaction(store_id,status,created_at DESC,id DESC);
ALTER TABLE app.reuse_transaction DROP CONSTRAINT ck_reuse_transaction_payment;
ALTER TABLE app.reuse_transaction ADD CONSTRAINT ck_reuse_transaction_payment CHECK
  (payment_state IN ('not_collected','demo_selection_only','pending_sandbox',
    'sandbox_confirmed','sandbox_failed','sandbox_cancelled','sandbox_expired',
    'offline_recorded','reconciliation_required','voided'));
CREATE TABLE app.reuse_transaction_event (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  transaction_id uuid NOT NULL REFERENCES app.reuse_transaction(id) ON DELETE RESTRICT,
  from_status text,
  to_status text NOT NULL,
  actor_user_id uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
  note text,
  occurred_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_reuse_transaction_event_order
  ON app.reuse_transaction_event(transaction_id,occurred_at,id);

ALTER TABLE app.payment DROP CONSTRAINT ck_payment_current_scope;
ALTER TABLE app.payment ADD CONSTRAINT ck_payment_current_scope CHECK
  ((mode='trove' AND subject_type='trove_order') OR
   (mode='reuse' AND subject_type='reuse_transaction'));
ALTER TABLE app.payment DROP CONSTRAINT ck_payment_method;
ALTER TABLE app.payment ADD CONSTRAINT ck_payment_method CHECK
  (method IN ('cod','safepay_sandbox','cash_handover'));
ALTER TABLE app.payment DROP CONSTRAINT ck_payment_state;
ALTER TABLE app.payment ADD CONSTRAINT ck_payment_state CHECK
  (state IN ('not_collected','pending_sandbox','sandbox_confirmed','sandbox_failed',
    'sandbox_cancelled','sandbox_expired','offline_recorded','reconciliation_required','voided'));
ALTER TABLE app.payment_attempt ALTER COLUMN order_id DROP NOT NULL;
ALTER TABLE app.payment_attempt ADD COLUMN reuse_transaction_id uuid
  REFERENCES app.reuse_transaction(id) ON DELETE RESTRICT;
ALTER TABLE app.payment_attempt ADD CONSTRAINT ck_payment_attempt_one_order
  CHECK (num_nonnulls(order_id,reuse_transaction_id)=1);
CREATE INDEX idx_payment_attempt_reuse ON app.payment_attempt(reuse_transaction_id,started_at DESC)
  WHERE reuse_transaction_id IS NOT NULL;
CREATE UNIQUE INDEX uq_payment_attempt_open_reuse ON app.payment_attempt(reuse_transaction_id)
  WHERE reuse_transaction_id IS NOT NULL AND state IN ('initializing','pending');

ALTER TABLE app.shipment ALTER COLUMN order_id DROP NOT NULL;
ALTER TABLE app.shipment ADD COLUMN reuse_transaction_id uuid UNIQUE
  REFERENCES app.reuse_transaction(id) ON DELETE RESTRICT;
ALTER TABLE app.shipment ADD CONSTRAINT ck_shipment_one_order
  CHECK (num_nonnulls(order_id,reuse_transaction_id)=1);

INSERT INTO ref.notification_type(code,label) VALUES
 ('reuse_reservation_created','RELAY reservation created'),
 ('reuse_reservation_renewed','RELAY reservation renewed'),
 ('reuse_reservation_cancelled','RELAY reservation cancelled'),
 ('reuse_order_placed','RELAY order placed'),
 ('reuse_order_status','RELAY order status changed')
ON CONFLICT (code) DO NOTHING;

REVOKE ALL ON app.reuse_reservation_event,app.reuse_transaction_event
  FROM PUBLIC,anon,authenticated,service_role,conflumix_app;
GRANT SELECT,INSERT ON app.reuse_reservation_event,app.reuse_transaction_event
  TO conflumix_api_login;
