-- Preserve a submitted review if its current product listing is later removed.
-- The immutable order item remains the review's purchase evidence.
ALTER TABLE app.review DROP CONSTRAINT ck_trove_review_item;
ALTER TABLE app.review ADD CONSTRAINT ck_trove_review_item
  CHECK ((mode = 'trove' AND sales_order_id IS NOT NULL AND order_item_id IS NOT NULL)
      OR (mode <> 'trove' AND order_item_id IS NULL AND product_listing_id IS NULL));
