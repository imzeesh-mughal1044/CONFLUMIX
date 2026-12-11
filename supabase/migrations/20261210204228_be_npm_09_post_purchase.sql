-- BE-NPM-09: verified TROVE order-item feedback and basic return decisions.
-- Keep the shared review table and all other marketplace review relationships.
ALTER TABLE app.review
  ADD COLUMN order_item_id uuid REFERENCES app.sales_order_item(id) ON DELETE RESTRICT,
  ADD COLUMN product_listing_id uuid REFERENCES app.product_listing(id) ON DELETE SET NULL;

ALTER TABLE app.review ADD CONSTRAINT ck_trove_review_item
  CHECK ((mode = 'trove' AND sales_order_id IS NOT NULL AND order_item_id IS NOT NULL
          AND product_listing_id IS NOT NULL)
      OR (mode <> 'trove' AND order_item_id IS NULL AND product_listing_id IS NULL));
ALTER TABLE app.review ADD CONSTRAINT ck_trove_review_comment
  CHECK (comment IS NULL OR char_length(comment) <= 2000);

-- The historical shared index permits one review per non-TROVE interaction.
DROP INDEX app.uq_review_author_context;
CREATE UNIQUE INDEX uq_review_author_context ON app.review
  (author_user_id, COALESCE(sales_order_id, reuse_transaction_id, task_id, donation_handover_id))
  WHERE mode <> 'trove';
CREATE UNIQUE INDEX uq_trove_review_order_item ON app.review(order_item_id)
  WHERE mode = 'trove';
CREATE INDEX idx_trove_review_public ON app.review
  (product_listing_id, created_at DESC, id DESC)
  WHERE mode = 'trove' AND status = 'published';
CREATE INDEX idx_trove_review_seller ON app.review
  (subject_user_id, created_at DESC, id DESC) WHERE mode = 'trove';
CREATE INDEX idx_trove_review_author ON app.review
  (author_user_id, created_at DESC, id DESC) WHERE mode = 'trove';

CREATE UNIQUE INDEX uq_return_order_item ON app.return_request(order_item_id);
CREATE TABLE app.return_request_event (
  id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
  request_id uuid NOT NULL REFERENCES app.return_request(id) ON DELETE RESTRICT,
  actor_user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
  from_status text,
  to_status text NOT NULL CHECK(to_status IN ('requested','approved','rejected','completed','cancelled')),
  note text,
  occurred_at timestamptz NOT NULL DEFAULT now()
);
CREATE INDEX idx_return_request_event ON app.return_request_event(request_id,occurred_at,id);

REVOKE ALL ON app.review,app.return_request,app.return_request_event
  FROM PUBLIC,anon,authenticated,service_role,conflumix_app;
GRANT SELECT,INSERT ON app.review TO conflumix_api_login;
GRANT SELECT,INSERT,UPDATE ON app.return_request TO conflumix_api_login;
GRANT SELECT,INSERT ON app.return_request_event TO conflumix_api_login;
GRANT SELECT ON app.review,app.return_request,app.return_request_event TO conflumix_analytics;
