-- CONFLUMIX migration 20261128000019: analytics_matviews
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Materialized views are created WITH NO DATA and remain unpopulated.
-- Unique indexes allow later REFRESH MATERIALIZED VIEW CONCURRENTLY by the analytics service.

DO $mv$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_class c
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = 'analytics' AND c.relname = 'mv_trove_return_patterns' AND c.relkind = 'm'
    ) THEN
        EXECUTE $ddl$CREATE MATERIALIZED VIEW analytics.mv_trove_return_patterns AS
SELECT
    date_trunc('month', rr.requested_at) AS month,
    oi.category_name_snapshot AS category_name,
    oi.listing_id,
    rr.reason_code,
    COUNT(*) AS return_count,
    SUM(rr.quantity) AS returned_quantity
FROM app.return_request rr
JOIN app.sales_order_item oi ON oi.id = rr.order_item_id
GROUP BY 1, 2, 3, 4
WITH NO DATA$ddl$;
    END IF;
END $mv$;

DO $mv$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_class c
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = 'analytics' AND c.relname = 'mv_reuse_price_benchmark_inputs' AND c.relkind = 'm'
    ) THEN
        EXECUTE $ddl$CREATE MATERIALIZED VIEW analytics.mv_reuse_price_benchmark_inputs AS
SELECT
    rt.id AS transaction_id,
    c.id AS category_id,
    c.name AS category_name,
    rl.condition,
    rt.agreed_price,
    rt.currency,
    rt.completed_at
FROM app.reuse_transaction rt
JOIN app.reuse_listing rl ON rl.id = rt.listing_id
JOIN ref.category c ON c.id = rl.category_id
WHERE rt.status = 'completed'
  AND rt.agreed_price > 0
WITH NO DATA$ddl$;
    END IF;
END $mv$;

DO $mv$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_class c
        JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE n.nspname = 'analytics' AND c.relname = 'mv_haven_impact_summary' AND c.relkind = 'm'
    ) THEN
        EXECUTE $ddl$CREATE MATERIALIZED VIEW analytics.mv_haven_impact_summary AS
WITH handover_impact AS (
    SELECT
        ir.handover_id,
        SUM(CASE WHEN m.metric_kind = 'recorded' THEN m.numeric_value ELSE 0 END) AS recorded_total,
        SUM(CASE WHEN m.metric_kind = 'estimated' THEN m.numeric_value ELSE 0 END) AS estimated_total
    FROM app.donation_impact_record ir
    LEFT JOIN app.donation_impact_metric m ON m.impact_record_id = ir.id
    GROUP BY ir.handover_id
)
SELECT
    date_trunc('month', h.completed_at) AS month,
    c.name AS category_name,
    COUNT(DISTINCT h.id) AS completed_handovers,
    SUM(h.quantity) AS total_quantity_handed_over,
    COALESCE(SUM(hi.recorded_total), 0) AS recorded_metric_total,
    COALESCE(SUM(hi.estimated_total), 0) AS estimated_metric_total
FROM app.donation_handover h
JOIN app.donation_resource dr ON dr.id = h.resource_id
JOIN ref.category c ON c.id = dr.category_id
LEFT JOIN handover_impact hi ON hi.handover_id = h.id
WHERE h.status = 'completed'
GROUP BY 1, 2
WITH NO DATA$ddl$;
    END IF;
END $mv$;

CREATE UNIQUE INDEX IF NOT EXISTS uq_mv_trove_return_patterns
    ON analytics.mv_trove_return_patterns (month, category_name, listing_id, reason_code);

CREATE UNIQUE INDEX IF NOT EXISTS uq_mv_reuse_benchmark_inputs
    ON analytics.mv_reuse_price_benchmark_inputs (transaction_id);

CREATE UNIQUE INDEX IF NOT EXISTS uq_mv_haven_impact_summary
    ON analytics.mv_haven_impact_summary (month, category_name);
