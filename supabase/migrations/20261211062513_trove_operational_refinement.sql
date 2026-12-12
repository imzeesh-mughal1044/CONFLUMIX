-- TROVE operational refinement. Private records remain accessible only through the API.
CREATE TABLE app.trove_order_archive (
  order_id uuid PRIMARY KEY REFERENCES app.sales_order(id) ON DELETE RESTRICT,
  store_id uuid NOT NULL REFERENCES app.store(id) ON DELETE RESTRICT,
  archived_by uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
  archived_at timestamptz NOT NULL DEFAULT now(),
  restored_at timestamptz,
  restored_by uuid REFERENCES app.app_user(id) ON DELETE RESTRICT
);
CREATE INDEX ix_trove_order_archive_store ON app.trove_order_archive(store_id,archived_at DESC)
  WHERE restored_at IS NULL;

ALTER TABLE app.return_request
  ADD COLUMN return_instructions text,
  ADD COLUMN return_courier_name text,
  ADD COLUMN return_tracking_reference text,
  ADD COLUMN received_at timestamptz,
  ADD COLUMN received_by uuid REFERENCES app.app_user(id) ON DELETE RESTRICT,
  ADD COLUMN restock_quantity integer,
  ADD COLUMN disposition text,
  ADD COLUMN assessment_note text;
ALTER TABLE app.return_request DROP CONSTRAINT ck_return_status;
ALTER TABLE app.return_request ADD CONSTRAINT ck_return_status
  CHECK(status IN ('requested','approved','rejected','received','completed','cancelled'));
ALTER TABLE app.return_request ADD CONSTRAINT ck_return_restock_quantity
  CHECK(restock_quantity IS NULL OR restock_quantity BETWEEN 0 AND quantity);
ALTER TABLE app.return_request ADD CONSTRAINT ck_return_disposition
  CHECK(disposition IS NULL OR disposition IN ('restockable','damaged'));
ALTER TABLE app.return_request ADD CONSTRAINT ck_return_instructions_length
  CHECK(return_instructions IS NULL OR length(return_instructions) <= 2000);
ALTER TABLE app.return_request ADD CONSTRAINT ck_return_tracking_length
  CHECK((return_courier_name IS NULL OR length(return_courier_name) <= 100)
    AND (return_tracking_reference IS NULL OR length(return_tracking_reference) <= 120));
ALTER TABLE app.return_request_event DROP CONSTRAINT return_request_event_to_status_check;
ALTER TABLE app.return_request_event ADD CONSTRAINT return_request_event_to_status_check
  CHECK(to_status IN ('requested','approved','rejected','received','completed','cancelled'));

CREATE TABLE app.trove_refund_resolution (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  order_id uuid NOT NULL REFERENCES app.sales_order(id) ON DELETE RESTRICT,
  return_request_id uuid REFERENCES app.return_request(id) ON DELETE RESTRICT,
  amount_minor bigint NOT NULL CHECK(amount_minor > 0),
  state text NOT NULL CHECK(state IN ('pending_provider','pending_offline','offline_recorded','provider_confirmed')),
  method text NOT NULL CHECK(method IN ('safepay_sandbox','cod')),
  recorded_by uuid REFERENCES app.app_user(id) ON DELETE RESTRICT,
  recorded_at timestamptz,
  offline_method text,
  offline_reference text,
  created_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ck_trove_refund_offline_evidence CHECK(
    state <> 'offline_recorded' OR
    (method='cod' AND recorded_by IS NOT NULL AND recorded_at IS NOT NULL
      AND offline_method IS NOT NULL AND length(trim(offline_method)) > 0
      AND offline_reference IS NOT NULL AND length(trim(offline_reference)) > 0))
);
CREATE UNIQUE INDEX uq_trove_refund_cancel ON app.trove_refund_resolution(order_id)
  WHERE return_request_id IS NULL;
CREATE UNIQUE INDEX uq_trove_refund_return ON app.trove_refund_resolution(return_request_id)
  WHERE return_request_id IS NOT NULL;
CREATE INDEX ix_trove_refund_order ON app.trove_refund_resolution(order_id,state);

REVOKE ALL ON app.trove_order_archive,app.trove_refund_resolution
  FROM PUBLIC,anon,authenticated,service_role,conflumix_app;
GRANT SELECT,INSERT,UPDATE ON app.trove_order_archive,app.trove_refund_resolution TO conflumix_api_login;
GRANT SELECT ON app.trove_order_archive,app.trove_refund_resolution TO conflumix_analytics;
