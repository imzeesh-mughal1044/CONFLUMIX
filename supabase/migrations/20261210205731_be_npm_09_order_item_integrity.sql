-- The order-item link must belong to the same order in reviews and returns.
ALTER TABLE app.sales_order_item ADD CONSTRAINT uq_sales_order_item_order_pair UNIQUE(id,order_id);
ALTER TABLE app.review ADD CONSTRAINT fk_trove_review_order_item_pair
  FOREIGN KEY(order_item_id,sales_order_id)
  REFERENCES app.sales_order_item(id,order_id) ON DELETE RESTRICT;
ALTER TABLE app.return_request ADD CONSTRAINT fk_return_order_item_pair
  FOREIGN KEY(order_item_id,order_id)
  REFERENCES app.sales_order_item(id,order_id) ON DELETE RESTRICT;
