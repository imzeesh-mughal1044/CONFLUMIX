-- BE-RUS-05: direct account ownership for personal RELAY items and durable negotiation events.
-- The app schema remains private. Browser roles receive no table privileges.
ALTER TABLE app.reuse_listing
  ADD COLUMN owner_user_id uuid REFERENCES app.app_user(id) ON DELETE RESTRICT;
ALTER TABLE app.reuse_listing ALTER COLUMN seller_profile_id DROP NOT NULL;
ALTER TABLE app.reuse_listing
  ADD CONSTRAINT ck_reuse_listing_one_owner CHECK (num_nonnulls(seller_profile_id, owner_user_id) = 1),
  ADD CONSTRAINT ck_reuse_personal_item CHECK (owner_user_id IS NULL OR (seller_type = 'individual' AND quantity = 1));
CREATE UNIQUE INDEX uq_reuse_personal_slug ON app.reuse_listing(owner_user_id, slug)
  WHERE owner_user_id IS NOT NULL;
CREATE INDEX idx_reuse_personal_management ON app.reuse_listing(owner_user_id, updated_at DESC, id DESC)
  WHERE owner_user_id IS NOT NULL;
ALTER TABLE app.reuse_listing DROP CONSTRAINT reuse_listing_payment_methods_allowed;
ALTER TABLE app.reuse_listing ADD CONSTRAINT reuse_listing_payment_methods_allowed
  CHECK (payment_methods <@ ARRAY['cod','safepay','cash_handover']::text[]);

ALTER TABLE app.reuse_negotiation
  ADD COLUMN version integer NOT NULL DEFAULT 1,
  ADD COLUMN listing_version integer,
  ADD COLUMN asking_price_snapshot numeric(14,2),
  ADD COLUMN accepted_offer_id uuid REFERENCES app.reuse_offer(id) ON DELETE RESTRICT;
ALTER TABLE app.reuse_negotiation
  ADD CONSTRAINT ck_reuse_negotiation_version CHECK (version > 0),
  ADD CONSTRAINT ck_reuse_negotiation_asking_snapshot CHECK (asking_price_snapshot IS NULL OR asking_price_snapshot > 0);
CREATE INDEX idx_reuse_negotiation_buyer ON app.reuse_negotiation(buyer_user_id, updated_at DESC, id DESC);
CREATE INDEX idx_reuse_negotiation_seller ON app.reuse_negotiation(seller_user_id, updated_at DESC, id DESC);

CREATE TABLE app.reuse_negotiation_event (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  negotiation_id uuid NOT NULL REFERENCES app.reuse_negotiation(id) ON DELETE RESTRICT,
  version integer NOT NULL CHECK (version > 0),
  actor_user_id uuid REFERENCES app.app_user(id) ON DELETE RESTRICT,
  action text NOT NULL CHECK (action IN ('submitted','countered','accepted','rejected','withdrawn','expired')),
  amount numeric(14,2) CHECK (amount IS NULL OR amount > 0),
  created_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT uq_reuse_negotiation_event_version UNIQUE (negotiation_id, version)
);
CREATE INDEX idx_reuse_negotiation_event_order ON app.reuse_negotiation_event(negotiation_id, version);

INSERT INTO ref.notification_type(code, label) VALUES
  ('offer_rejected', 'Offer rejected'),
  ('offer_withdrawn', 'Offer withdrawn'),
  ('offer_expired', 'Offer expired')
ON CONFLICT (code) DO NOTHING;

REVOKE ALL ON app.reuse_negotiation_event FROM PUBLIC, anon, authenticated, conflumix_app;
GRANT SELECT, INSERT ON app.reuse_negotiation_event TO conflumix_api_login;
