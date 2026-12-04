-- CONFLUMIX migration 20261128000018: analytics_views
-- Source: docs/database/schema.sql and docs/database/MIGRATION_PLAN.md
-- Scope: managed Supabase PostgreSQL; no application secrets in this file.
-- Descriptive read models only. No predictive analytics, scoring or ranking.

CREATE OR REPLACE VIEW analytics.v_trove_listing_supply AS
SELECT
    pl.id AS listing_id,
    pl.store_id,
    pl.seller_profile_id,
    c.name AS category_name,
    l.name AS locality_name,
    pl.status,
    pl.price,
    pl.currency,
    pl.stock_quantity,
    pl.created_at,
    pl.published_at
FROM app.product_listing pl
JOIN ref.category c ON c.id = pl.category_id
LEFT JOIN ref.locality l ON l.id = pl.locality_id;

CREATE OR REPLACE VIEW analytics.v_trove_order_activity AS
SELECT
    o.id AS order_id,
    o.reference,
    o.status,
    o.currency,
    o.subtotal,
    o.discount_total,
    o.total,
    o.placed_at,
    o.completed_at,
    oi.listing_id,
    oi.title_snapshot,
    oi.category_name_snapshot,
    oi.quantity,
    oi.unit_price,
    oi.subtotal AS line_subtotal,
    COALESCE(oi.original_unit_price, oi.unit_price) AS pre_promotion_unit_price
FROM app.sales_order o
JOIN app.sales_order_item oi ON oi.order_id = o.id;

CREATE OR REPLACE VIEW analytics.v_trove_return_reasons AS
SELECT
    rr.id AS return_request_id,
    rr.order_id,
    oi.listing_id,
    oi.category_name_snapshot,
    rr.reason_code,
    rref.label AS reason_label,
    rr.quantity,
    rr.status,
    rr.requested_at,
    rr.decided_at
FROM app.return_request rr
JOIN app.sales_order_item oi ON oi.id = rr.order_item_id
JOIN ref.return_reason rref ON rref.code = rr.reason_code;

CREATE OR REPLACE VIEW analytics.v_reuse_supply AS
SELECT
    rl.id AS listing_id,
    rl.seller_profile_id,
    c.name AS category_name,
    l.name AS locality_name,
    rl.condition,
    rl.classification,
    rl.seller_type,
    rl.status,
    rl.availability,
    rl.asking_price,
    rl.currency,
    rl.created_at,
    rl.published_at
FROM app.reuse_listing rl
JOIN ref.category c ON c.id = rl.category_id
LEFT JOIN ref.locality l ON l.id = rl.locality_id;

CREATE OR REPLACE VIEW analytics.v_reuse_completed_transactions AS
SELECT
    rt.id AS transaction_id,
    rt.reference,
    rt.listing_id,
    c.name AS category_name,
    l.name AS locality_name,
    rl.condition,
    rl.classification,
    rl.seller_type,
    rt.agreed_price,
    rt.currency,
    rt.created_at,
    rt.completed_at,
    EXTRACT(EPOCH FROM (rt.completed_at - rl.published_at)) / 86400.0 AS days_listed
FROM app.reuse_transaction rt
JOIN app.reuse_listing rl ON rl.id = rt.listing_id
JOIN ref.category c ON c.id = rl.category_id
LEFT JOIN ref.locality l ON l.id = rl.locality_id
WHERE rt.status = 'completed';

CREATE OR REPLACE VIEW analytics.v_reuse_offer_conversion AS
SELECT
    n.id AS negotiation_id,
    n.listing_id,
    n.status AS negotiation_status,
    n.created_at AS negotiation_started_at,
    COUNT(o.id) AS offer_count,
    MAX(o.amount) AS highest_offer_amount,
    MIN(o.created_at) AS first_offer_at,
    MAX(o.created_at) AS last_offer_at
FROM app.reuse_negotiation n
LEFT JOIN app.reuse_offer o ON o.negotiation_id = n.id
GROUP BY n.id;

CREATE OR REPLACE VIEW analytics.v_forge_task_demand AS
SELECT
    t.id AS task_id,
    c.name AS category_name,
    l.name AS locality_name,
    t.status,
    t.budget_type,
    t.budget_amount,
    t.currency,
    t.deadline,
    t.created_at,
    t.published_at
FROM app.task t
LEFT JOIN ref.category c ON c.id = t.category_id
LEFT JOIN ref.locality l ON l.id = t.locality_id;

CREATE OR REPLACE VIEW analytics.v_forge_skill_demand AS
SELECT
    s.id AS skill_id,
    s.name AS skill_name,
    s.group_name,
    COUNT(ts.task_id) AS task_count,
    COUNT(DISTINCT t.owner_user_id) AS distinct_owners
FROM ref.skill s
LEFT JOIN app.task_skill ts ON ts.skill_id = s.id
LEFT JOIN app.task t ON t.id = ts.task_id
GROUP BY s.id;

CREATE OR REPLACE VIEW analytics.v_forge_proposal_outcomes AS
SELECT
    p.task_id,
    p.solver_user_id,
    p.status,
    p.proposed_compensation,
    p.currency,
    p.submitted_at,
    p.withdrawn_at,
    ta.status AS assignment_status,
    tc.outcome AS completion_outcome,
    tc.completed_at
FROM app.task_proposal p
LEFT JOIN app.task_assignment ta ON ta.proposal_id = p.id
LEFT JOIN app.task_completion tc ON tc.assignment_id = ta.id;

CREATE OR REPLACE VIEW analytics.v_haven_resource_supply AS
SELECT
    dr.id AS resource_id,
    c.name AS category_name,
    l.name AS locality_name,
    dr.condition,
    dr.donor_type,
    dr.urgency,
    dr.status,
    dr.availability,
    dr.total_quantity,
    dr.available_quantity,
    dr.unit,
    dr.created_at,
    dr.published_at
FROM app.donation_resource dr
JOIN ref.category c ON c.id = dr.category_id
LEFT JOIN ref.locality l ON l.id = dr.locality_id;

CREATE OR REPLACE VIEW analytics.v_haven_need_coverage AS
SELECT
    n.id AS need_id,
    c.name AS category_name,
    l.name AS locality_name,
    n.status,
    n.urgency,
    n.quantity_required,
    n.quantity_fulfilled,
    n.unit,
    n.needed_by,
    n.created_at,
    COALESCE(SUM(a.quantity) FILTER (WHERE a.status = 'reserved'), 0) AS reserved_quantity,
    COALESCE(SUM(a.quantity) FILTER (WHERE a.status = 'handed_over'), 0) AS handed_over_quantity
FROM app.donation_need n
JOIN ref.category c ON c.id = n.category_id
LEFT JOIN ref.locality l ON l.id = n.locality_id
LEFT JOIN app.donation_allocation a ON a.need_id = n.id
GROUP BY n.id, c.name, l.name;

CREATE OR REPLACE VIEW analytics.v_haven_handover_activity AS
SELECT
    h.id AS handover_id,
    h.resource_id,
    h.claim_id,
    h.quantity,
    h.method,
    h.status,
    h.created_at,
    h.completed_at,
    EXTRACT(EPOCH FROM (h.completed_at - h.created_at)) / 3600.0 AS hours_to_completion
FROM app.donation_handover h;

CREATE OR REPLACE VIEW analytics.v_item_lifecycle AS
SELECT
    i.id AS item_id,
    i.canonical_title,
    i.origin_mode,
    i.current_mode,
    i.current_state,
    t.sequence,
    t.source_mode,
    t.source_type,
    t.source_id,
    t.target_mode,
    t.target_type,
    t.target_id,
    t.status AS transition_status,
    t.confirmed_at,
    t.created_at AS transition_created_at
FROM app.item i
LEFT JOIN app.item_transition t ON t.item_id = i.id;

CREATE OR REPLACE VIEW analytics.v_platform_activity_daily AS
SELECT
    date_trunc('day', created_at) AS activity_day,
    entity_type,
    action,
    COUNT(*) AS event_count,
    COUNT(DISTINCT actor_user_id) AS distinct_actors
FROM app.activity_record
GROUP BY 1, 2, 3;
