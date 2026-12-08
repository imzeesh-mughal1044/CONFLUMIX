-- CONFLUMIX migration 20261206214459: BE-NPM-02 category and attribute configuration.
-- Private app-schema records are accessed only through the authenticated ASP.NET Core API.

-- The composite key lets configuration ownership be enforced entirely by PostgreSQL:
-- a configuration's store, seller and marketplace mode must describe the same store row.
ALTER TABLE app.store
    ADD CONSTRAINT uq_store_id_seller_mode UNIQUE (id, seller_profile_id, mode);

CREATE TABLE IF NOT EXISTS app.seller_category_configuration (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    seller_profile_id   uuid NOT NULL REFERENCES app.seller_profile(id) ON DELETE CASCADE,
    store_id            uuid NOT NULL,
    mode                text NOT NULL DEFAULT 'trove',
    version             integer NOT NULL DEFAULT 1,
    completed_at        timestamptz,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_seller_category_configuration_mode CHECK (mode = 'trove'),
    CONSTRAINT ck_seller_category_configuration_version CHECK (version > 0),
    CONSTRAINT fk_seller_category_configuration_store_owner
        FOREIGN KEY (store_id, seller_profile_id, mode)
        REFERENCES app.store(id, seller_profile_id, mode)
        ON DELETE CASCADE,
    CONSTRAINT uq_seller_category_configuration UNIQUE (seller_profile_id, store_id, mode)
);

CREATE TABLE IF NOT EXISTS app.seller_category_selection (
    configuration_id    uuid NOT NULL REFERENCES app.seller_category_configuration(id) ON DELETE CASCADE,
    category_id         uuid NOT NULL REFERENCES ref.category(id) ON DELETE RESTRICT,
    created_at          timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (configuration_id, category_id)
);
CREATE INDEX IF NOT EXISTS idx_seller_category_selection_category
    ON app.seller_category_selection (category_id);

CREATE TABLE IF NOT EXISTS app.seller_attribute_selection (
    configuration_id    uuid NOT NULL REFERENCES app.seller_category_configuration(id) ON DELETE CASCADE,
    attribute_id        uuid NOT NULL REFERENCES ref.category_attribute_definition(id) ON DELETE RESTRICT,
    created_at          timestamptz NOT NULL DEFAULT now(),
    PRIMARY KEY (configuration_id, attribute_id)
);

CREATE TABLE IF NOT EXISTS app.seller_custom_category (
    id                      uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    configuration_id        uuid NOT NULL REFERENCES app.seller_category_configuration(id) ON DELETE CASCADE,
    parent_category_id      uuid REFERENCES ref.category(id) ON DELETE RESTRICT,
    parent_custom_category_id uuid,
    name                    text NOT NULL,
    description             text,
    sort_order              integer NOT NULL DEFAULT 0,
    is_active               boolean NOT NULL DEFAULT true,
    created_at              timestamptz NOT NULL DEFAULT now(),
    updated_at              timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_seller_custom_category_name CHECK (length(btrim(name)) BETWEEN 1 AND 80),
    CONSTRAINT uq_seller_custom_category_configuration_id UNIQUE (configuration_id, id),
    CONSTRAINT fk_seller_custom_category_parent_owner
        FOREIGN KEY (configuration_id, parent_custom_category_id)
        REFERENCES app.seller_custom_category(configuration_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT ck_seller_custom_category_parent CHECK (
        num_nonnulls(parent_category_id, parent_custom_category_id) <= 1
    )
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_seller_custom_category_name
    ON app.seller_custom_category (
        configuration_id,
        coalesce(parent_category_id, '00000000-0000-0000-0000-000000000000'::uuid),
        coalesce(parent_custom_category_id, '00000000-0000-0000-0000-000000000000'::uuid),
        lower(name)
    ) WHERE is_active;

CREATE TABLE IF NOT EXISTS app.seller_custom_attribute_definition (
    id                  uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    configuration_id    uuid NOT NULL REFERENCES app.seller_category_configuration(id) ON DELETE CASCADE,
    category_id         uuid REFERENCES ref.category(id) ON DELETE RESTRICT,
    custom_category_id  uuid,
    key                 text NOT NULL,
    label               text NOT NULL,
    data_type           text NOT NULL,
    unit                text,
    is_required         boolean NOT NULL DEFAULT false,
    allowed_values      jsonb,
    validation          jsonb,
    sort_order          integer NOT NULL DEFAULT 0,
    is_active           boolean NOT NULL DEFAULT true,
    created_at          timestamptz NOT NULL DEFAULT now(),
    updated_at          timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT fk_seller_custom_attribute_category_owner
        FOREIGN KEY (configuration_id, custom_category_id)
        REFERENCES app.seller_custom_category(configuration_id, id)
        ON DELETE RESTRICT,
    CONSTRAINT ck_seller_custom_attribute_target CHECK (num_nonnulls(category_id, custom_category_id) = 1),
    CONSTRAINT ck_seller_custom_attribute_key CHECK (key ~ '^[a-z0-9]+(?:_[a-z0-9]+)*$'),
    CONSTRAINT ck_seller_custom_attribute_label CHECK (length(btrim(label)) BETWEEN 1 AND 80),
    CONSTRAINT ck_seller_custom_attribute_type CHECK (data_type IN ('text','number','boolean','single_choice','multi_choice')),
    CONSTRAINT ck_seller_custom_attribute_options CHECK (
        (data_type IN ('single_choice','multi_choice') AND jsonb_typeof(allowed_values) = 'array' AND jsonb_array_length(allowed_values) >= 2)
        OR (data_type NOT IN ('single_choice','multi_choice') AND allowed_values IS NULL)
    )
);
CREATE UNIQUE INDEX IF NOT EXISTS uq_seller_custom_attribute_category_key
    ON app.seller_custom_attribute_definition (configuration_id, category_id, key)
    WHERE category_id IS NOT NULL AND is_active;
CREATE UNIQUE INDEX IF NOT EXISTS uq_seller_custom_attribute_custom_category_key
    ON app.seller_custom_attribute_definition (configuration_id, custom_category_id, key)
    WHERE custom_category_id IS NOT NULL AND is_active;

DROP TRIGGER IF EXISTS trg_seller_category_configuration_updated_at ON app.seller_category_configuration;
CREATE TRIGGER trg_seller_category_configuration_updated_at
BEFORE UPDATE ON app.seller_category_configuration
FOR EACH ROW EXECUTE FUNCTION app.set_updated_at();
DROP TRIGGER IF EXISTS trg_seller_custom_category_updated_at ON app.seller_custom_category;
CREATE TRIGGER trg_seller_custom_category_updated_at
BEFORE UPDATE ON app.seller_custom_category
FOR EACH ROW EXECUTE FUNCTION app.set_updated_at();
DROP TRIGGER IF EXISTS trg_seller_custom_attribute_definition_updated_at ON app.seller_custom_attribute_definition;
CREATE TRIGGER trg_seller_custom_attribute_definition_updated_at
BEFORE UPDATE ON app.seller_custom_attribute_definition
FOR EACH ROW EXECUTE FUNCTION app.set_updated_at();

COMMENT ON TABLE app.seller_category_configuration IS 'Owner-scoped TROVE category setup and completion state.';
COMMENT ON TABLE app.seller_category_selection IS 'Selected authoritative TROVE parent/subcategory records.';
COMMENT ON TABLE app.seller_attribute_selection IS 'Optional standard attributes selected for a seller listing form.';
COMMENT ON TABLE app.seller_custom_category IS 'Seller-owned category labels; never part of the shared taxonomy.';
COMMENT ON TABLE app.seller_custom_attribute_definition IS 'Seller-owned typed listing fields with non-destructive deactivation.';

REVOKE ALL ON
    app.seller_category_configuration,
    app.seller_category_selection,
    app.seller_attribute_selection,
    app.seller_custom_category,
    app.seller_custom_attribute_definition
FROM PUBLIC, anon, authenticated;

GRANT SELECT, INSERT, UPDATE ON app.seller_category_configuration TO conflumix_app;
GRANT SELECT, INSERT, DELETE ON app.seller_category_selection TO conflumix_app;
GRANT SELECT, INSERT, DELETE ON app.seller_attribute_selection TO conflumix_app;
GRANT SELECT, INSERT, UPDATE ON app.seller_custom_category TO conflumix_app;
GRANT SELECT, INSERT, UPDATE ON app.seller_custom_attribute_definition TO conflumix_app;
