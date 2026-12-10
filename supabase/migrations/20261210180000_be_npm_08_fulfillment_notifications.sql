-- BE-NPM-08 refinement. Private, additive, no fabricated historical values.
ALTER TABLE app.notification
  ADD COLUMN mode text,
  ADD COLUMN priority text NOT NULL DEFAULT 'normal',
  ADD COLUMN dedupe_key text,
  ADD COLUMN metadata jsonb NOT NULL DEFAULT '{}'::jsonb;
ALTER TABLE app.notification
  ADD CONSTRAINT ck_notification_mode CHECK (mode IS NULL OR mode IN ('trove','reuse','forge','haven','account')),
  ADD CONSTRAINT ck_notification_priority CHECK (priority IN ('normal','important','urgent')),
  ADD CONSTRAINT ck_notification_metadata CHECK (jsonb_typeof(metadata)='object' AND length(metadata::text)<=4096),
  ADD CONSTRAINT ck_notification_deep_link CHECK (deep_link IS NULL OR (deep_link LIKE '/%' AND deep_link NOT LIKE '//%' AND position(chr(92) in deep_link)=0));
CREATE UNIQUE INDEX uq_notification_recipient_dedupe ON app.notification(recipient_user_id,dedupe_key) WHERE dedupe_key IS NOT NULL;
CREATE INDEX idx_notification_recipient_mode ON app.notification(recipient_user_id,mode,created_at DESC);

INSERT INTO ref.notification_type(code,label) VALUES
 ('trove_order_placed','TROVE order placed'),
 ('trove_payment_confirmed','TROVE payment confirmed'),
 ('trove_payment_failed','TROVE payment failed'),
 ('trove_stock_low','TROVE stock low'),
 ('trove_stock_out','TROVE stock out'),
 ('trove_order_updated','TROVE order updated'),
 ('trove_order_cancelled','TROVE order cancelled'),
 ('trove_delivery_delayed','TROVE delivery delayed'),
 ('trove_delivery_failed','TROVE delivery failed'),
 ('trove_delivery_completed','TROVE delivery completed'),
 ('trove_engagement','TROVE product interest')
ON CONFLICT(code) DO NOTHING;

CREATE TABLE app.store_shipping_policy(
  store_id uuid PRIMARY KEY REFERENCES app.store(id) ON DELETE CASCADE,
  method text NOT NULL,
  coverage text NOT NULL,
  selected_city_ids uuid[] NOT NULL DEFAULT '{}',
  processing_min_days integer NOT NULL,
  processing_max_days integer NOT NULL,
  transit_min_days integer NOT NULL,
  transit_max_days integer NOT NULL,
  delivery_charge numeric(14,2) NOT NULL,
  free_delivery boolean NOT NULL DEFAULT false,
  version integer NOT NULL DEFAULT 1,
  created_at timestamptz NOT NULL DEFAULT now(),
  updated_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ck_shipping_method CHECK(method IN ('seller_delivery','courier')),
  CONSTRAINT ck_shipping_coverage CHECK(coverage IN ('city','selected_cities','pakistan')),
  CONSTRAINT ck_shipping_processing CHECK(processing_min_days BETWEEN 0 AND 30 AND processing_max_days BETWEEN processing_min_days AND 30),
  CONSTRAINT ck_shipping_transit CHECK(transit_min_days BETWEEN 0 AND 45 AND transit_max_days BETWEEN transit_min_days AND 45),
  CONSTRAINT ck_shipping_charge CHECK(delivery_charge BETWEEN 0 AND 100000),
  CONSTRAINT ck_shipping_free CHECK(NOT free_delivery OR delivery_charge=0),
  CONSTRAINT ck_shipping_selected CHECK(coverage<>'selected_cities' OR cardinality(selected_city_ids)>0)
);

ALTER TABLE app.sales_order
 ADD COLUMN recipient_name_snapshot text,
 ADD COLUMN contact_email_snapshot text,
 ADD COLUMN contact_phone_snapshot text,
 ADD COLUMN address_snapshot jsonb,
 ADD COLUMN delivery_method_snapshot text,
 ADD COLUMN delivery_charge numeric(14,2),
 ADD COLUMN processing_min_days_snapshot integer,
 ADD COLUMN processing_max_days_snapshot integer,
 ADD COLUMN transit_min_days_snapshot integer,
 ADD COLUMN transit_max_days_snapshot integer,
 ADD COLUMN original_delivery_from date,
 ADD COLUMN original_delivery_to date;
ALTER TABLE app.user_address
 ADD COLUMN area text,
 ADD COLUMN province text,
 ADD COLUMN contact_phone text,
 ADD COLUMN contact_email text,
 ADD COLUMN landmark text,
 ADD COLUMN delivery_instructions text;
ALTER TABLE app.product_listing ADD COLUMN low_stock_threshold integer;
ALTER TABLE app.product_listing ADD CONSTRAINT ck_product_low_stock_threshold
  CHECK(low_stock_threshold IS NULL OR low_stock_threshold BETWEEN 1 AND 100000);
ALTER TABLE app.sales_order
 ADD CONSTRAINT ck_order_delivery_charge CHECK(delivery_charge IS NULL OR delivery_charge>=0),
 ADD CONSTRAINT ck_order_address_object CHECK(address_snapshot IS NULL OR jsonb_typeof(address_snapshot)='object');

CREATE TABLE app.shipment(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 order_id uuid NOT NULL UNIQUE REFERENCES app.sales_order(id) ON DELETE RESTRICT,
 tracking_reference text NOT NULL UNIQUE,
 method text NOT NULL CHECK(method IN ('seller_delivery','courier')),
 status text NOT NULL DEFAULT 'placed' CHECK(status IN
   ('placed','confirmed','processing','dispatched','out_for_delivery','delivered','failed_delivery','cancelled')),
 original_estimate_from date NOT NULL,
 original_estimate_to date NOT NULL,
 revised_estimate_from date,
 revised_estimate_to date,
 delay_reason text,
 courier_name text,
 courier_reference text,
 dispatched_at timestamptz,
 delivered_at timestamptz,
 version integer NOT NULL DEFAULT 1 CHECK(version>0),
 created_at timestamptz NOT NULL DEFAULT now(),
 updated_at timestamptz NOT NULL DEFAULT now(),
 CONSTRAINT ck_shipment_estimate CHECK(original_estimate_to>=original_estimate_from AND
  ((revised_estimate_from IS NULL AND revised_estimate_to IS NULL) OR
   (revised_estimate_from IS NOT NULL AND revised_estimate_to>=revised_estimate_from))),
 CONSTRAINT ck_shipment_delay CHECK((delay_reason IS NULL)=(revised_estimate_from IS NULL))
);
CREATE INDEX idx_shipment_status ON app.shipment(status,updated_at DESC);
CREATE TABLE app.shipment_event(
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
 shipment_id uuid NOT NULL REFERENCES app.shipment(id) ON DELETE CASCADE,
 event_type text NOT NULL,
 actor_user_id uuid REFERENCES app.app_user(id) ON DELETE SET NULL,
 note text,
 locality_id uuid REFERENCES ref.locality(id) ON DELETE SET NULL,
 revised_estimate_from date,
 revised_estimate_to date,
 occurred_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_shipment_event_order ON app.shipment_event(shipment_id,occurred_at,id);

REVOKE ALL ON app.store_shipping_policy,app.shipment,app.shipment_event
 FROM PUBLIC,anon,authenticated,service_role,conflumix_app;
GRANT SELECT,INSERT,UPDATE ON app.store_shipping_policy,app.shipment,app.shipment_event TO conflumix_api_login;
REVOKE ALL ON app.notification,app.user_address FROM PUBLIC,anon,authenticated,service_role,conflumix_app;
GRANT SELECT,INSERT,UPDATE ON app.notification,app.user_address TO conflumix_api_login;
