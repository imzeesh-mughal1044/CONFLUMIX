-- BE-RUS-01: reuse the private seller category configuration model for RELAY.
-- The existing composite store FK keeps seller, store and mode aligned.
ALTER TABLE app.seller_category_configuration
    DROP CONSTRAINT ck_seller_category_configuration_mode;
ALTER TABLE app.seller_category_configuration
    ADD CONSTRAINT ck_seller_category_configuration_mode
    CHECK (mode IN ('trove', 'reuse'));

COMMENT ON TABLE app.seller_category_configuration IS
    'Private seller/store/mode-scoped category setup and completion state for TROVE and RELAY.';
