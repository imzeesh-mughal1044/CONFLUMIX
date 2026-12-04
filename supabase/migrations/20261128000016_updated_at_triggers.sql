-- CONFLUMIX migration 20261128000016: updated_at_triggers
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Re-runnable trigger provisioning: existing triggers are dropped before recreation.
-- app.set_updated_at() has a locked search_path because it only needs pg_catalog.now().

CREATE OR REPLACE FUNCTION app.set_updated_at()
RETURNS trigger
LANGUAGE plpgsql
SET search_path = pg_catalog, pg_temp
AS $$
BEGIN
    NEW.updated_at = now();
    RETURN NEW;
END;
$$;

DO $$
DECLARE
    t text;
    tables text[] := ARRAY[
        'ref.locality','ref.category','ref.category_attribute_definition','ref.skill',
        'app.app_user','app.uploaded_asset','app.user_profile','app.user_setting','app.user_address',
        'app.verification_request','app.seller_profile','app.seller_participation','app.store',
        'app.shop_section','app.organization','app.item',
        'app.product_listing','app.listing_variant','app.promotion','app.purchase_requirement',
        'app.cart','app.sales_order','app.reuse_listing','app.reuse_negotiation',
        'app.reuse_transaction','app.reuse_inspection','app.reuse_handover','app.task','app.task_proposal',
        'app.donation_resource','app.donation_need','app.donation_claim','app.donation_handover',
        'app.review','app.moderation_record','app.bulk_operation'
    ];
BEGIN
    FOREACH t IN ARRAY tables LOOP
        EXECUTE format(
            'DROP TRIGGER IF EXISTS %I ON %s; CREATE TRIGGER %I BEFORE UPDATE ON %s FOR EACH ROW EXECUTE FUNCTION app.set_updated_at()',
            'trg_' || split_part(t, '.', 2) || '_updated_at',
            t,
            'trg_' || split_part(t, '.', 2) || '_updated_at',
            t
        );
    END LOOP;
END;
$$;
