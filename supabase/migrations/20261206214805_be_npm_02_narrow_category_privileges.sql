-- CONFLUMIX migration 20261206214805: enforce BE-NPM-02 runtime least privilege.
-- Hosted default privileges grant full table CRUD to conflumix_app, so revoke
-- inherited grants before applying the endpoint-specific operations.

REVOKE ALL ON
    app.seller_category_configuration,
    app.seller_category_selection,
    app.seller_attribute_selection,
    app.seller_custom_category,
    app.seller_custom_attribute_definition
FROM conflumix_app;

GRANT SELECT, INSERT, UPDATE ON app.seller_category_configuration TO conflumix_app;
GRANT SELECT, INSERT, DELETE ON app.seller_category_selection TO conflumix_app;
GRANT SELECT, INSERT, DELETE ON app.seller_attribute_selection TO conflumix_app;
GRANT SELECT, INSERT, UPDATE ON app.seller_custom_category TO conflumix_app;
GRANT SELECT, INSERT, UPDATE ON app.seller_custom_attribute_definition TO conflumix_app;
