-- RELAY professional local handover and post-purchase resolution.
ALTER TABLE app.reuse_handover
  ADD COLUMN version integer NOT NULL DEFAULT 1,
  ADD COLUMN proposed_at timestamptz,
  ADD COLUMN buyer_accepted_at timestamptz,
  ADD CONSTRAINT ck_reuse_handover_version CHECK(version>0);
ALTER TABLE app.reuse_inspection
  ADD COLUMN outcome text CHECK(outcome IN ('accepted','rejected')),
  ADD COLUMN buyer_reason text,
  ADD CONSTRAINT ck_reuse_inspection_reason CHECK
    (outcome<>'rejected' OR length(trim(coalesce(buyer_reason,''))) BETWEEN 5 AND 1000);

-- Shared return request and event machinery; each request belongs to exactly one mode.
ALTER TABLE app.return_request ALTER COLUMN order_id DROP NOT NULL;
ALTER TABLE app.return_request ALTER COLUMN order_item_id DROP NOT NULL;
ALTER TABLE app.return_request
  ADD COLUMN reuse_transaction_id uuid REFERENCES app.reuse_transaction(id) ON DELETE RESTRICT,
  ADD CONSTRAINT ck_return_one_marketplace CHECK
    (num_nonnulls(order_id,reuse_transaction_id)=1 AND
     ((order_id IS NOT NULL AND order_item_id IS NOT NULL) OR
      (reuse_transaction_id IS NOT NULL AND order_item_id IS NULL)));
CREATE UNIQUE INDEX uq_return_reuse_transaction
  ON app.return_request(reuse_transaction_id) WHERE reuse_transaction_id IS NOT NULL;
CREATE INDEX idx_return_reuse_status ON app.return_request(reuse_transaction_id,status,requested_at DESC)
  WHERE reuse_transaction_id IS NOT NULL;

CREATE TABLE app.reuse_refund_resolution (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  transaction_id uuid NOT NULL REFERENCES app.reuse_transaction(id) ON DELETE RESTRICT,
  return_request_id uuid REFERENCES app.return_request(id) ON DELETE RESTRICT,
  amount_minor bigint NOT NULL CHECK(amount_minor>0),
  method text NOT NULL CHECK(method IN ('safepay_sandbox','cod','cash_handover')),
  state text NOT NULL CHECK(state IN ('pending_provider','pending_offline','offline_recorded','provider_confirmed')),
  recorded_by uuid REFERENCES app.app_user(id) ON DELETE RESTRICT,
  recorded_at timestamptz,
  offline_method text,
  offline_reference text,
  created_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ck_reuse_refund_offline_evidence CHECK
    (state<>'offline_recorded' OR
      (recorded_by IS NOT NULL AND recorded_at IS NOT NULL AND
       length(trim(coalesce(offline_method,'')))>0 AND
       length(trim(coalesce(offline_reference,'')))>0))
);
CREATE UNIQUE INDEX uq_reuse_refund_return ON app.reuse_refund_resolution(return_request_id)
  WHERE return_request_id IS NOT NULL;
CREATE INDEX idx_reuse_refund_order ON app.reuse_refund_resolution(transaction_id,created_at DESC);
INSERT INTO ref.notification_type(code,label) VALUES
 ('reuse_handover_updated','RELAY handover updated'),
 ('reuse_return_updated','RELAY return updated'),
 ('reuse_review_published','RELAY review published')
ON CONFLICT(code) DO NOTHING;

REVOKE ALL ON app.reuse_refund_resolution FROM PUBLIC,anon,authenticated,service_role,conflumix_app;
GRANT SELECT,INSERT,UPDATE ON app.reuse_refund_resolution TO conflumix_api_login;
GRANT SELECT ON app.reuse_refund_resolution TO conflumix_analytics;
