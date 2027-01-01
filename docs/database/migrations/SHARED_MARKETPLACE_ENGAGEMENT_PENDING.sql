-- ARCHIVED APPROVED PROPOSAL, 2026-12-24. Do not execute this documentation copy.
-- After lead approval and hosted history/schema/default privilege/Storage preflight,
-- the unchanged SQL body was applied as 20261224172243_shared_marketplace_engagement.
-- Executable source: supabase/migrations/20261224172243_shared_marketplace_engagement.sql.
-- No existing showcase/business/RELAY engagement records are changed or backfilled.
BEGIN;
CREATE TABLE app.marketplace_engagement_collection (
    singleton boolean PRIMARY KEY DEFAULT true CHECK(singleton),
    started_at timestamptz NOT NULL DEFAULT clock_timestamp()
);
CREATE TABLE app.marketplace_engagement_event (
    id uuid PRIMARY KEY,
    entity_type text NOT NULL CHECK(entity_type IN ('product','reuse_listing','task','need','resource')),
    entity_id uuid NOT NULL,
    -- Generated foreign keys keep authoritative entity identity without a parallel entity registry.
    product_id uuid GENERATED ALWAYS AS (CASE WHEN entity_type='product' THEN entity_id END) STORED REFERENCES app.product_listing(id) ON DELETE RESTRICT,
    reuse_listing_id uuid GENERATED ALWAYS AS (CASE WHEN entity_type='reuse_listing' THEN entity_id END) STORED REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    task_id uuid GENERATED ALWAYS AS (CASE WHEN entity_type='task' THEN entity_id END) STORED REFERENCES app.task(id) ON DELETE RESTRICT,
    need_id uuid GENERATED ALWAYS AS (CASE WHEN entity_type='need' THEN entity_id END) STORED REFERENCES app.donation_need(id) ON DELETE RESTRICT,
    resource_id uuid GENERATED ALWAYS AS (CASE WHEN entity_type='resource' THEN entity_id END) STORED REFERENCES app.donation_resource(id) ON DELETE RESTRICT,
    event_type text NOT NULL CHECK(event_type IN ('impression','listing_click','detail_view','contact_initiation')),
    source text NOT NULL CHECK(source IN ('search','category','homepage','related','saved','discovery','direct','other')),
    occurred_at timestamptz NOT NULL,
    received_at timestamptz NOT NULL DEFAULT clock_timestamp(),
    visitor_key text NOT NULL CHECK(visitor_key ~ '^[au]:[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$'),
    window_bucket bigint NOT NULL,
    impression_id uuid REFERENCES app.marketplace_engagement_event(id) ON DELETE RESTRICT,
    CHECK(occurred_at BETWEEN received_at-interval '5 minutes' AND received_at+interval '30 seconds'),
    CHECK(impression_id IS NULL OR event_type='listing_click'),
    CHECK(event_type<>'impression' OR source<>'direct'),
    UNIQUE(entity_type,entity_id,event_type,source,visitor_key,window_bucket)
);
CREATE UNIQUE INDEX marketplace_engagement_attributed_click ON app.marketplace_engagement_event(impression_id) WHERE impression_id IS NOT NULL;
CREATE INDEX marketplace_engagement_entity_time ON app.marketplace_engagement_event(entity_type,entity_id,occurred_at,id);
-- No raw event access for browser/service roles; no broad/default/Storage grants.
REVOKE ALL ON app.marketplace_engagement_event,app.marketplace_engagement_collection FROM PUBLIC,anon,authenticated,service_role,conflumix_app,conflumix_analytics;
ALTER TABLE app.marketplace_engagement_event ENABLE ROW LEVEL SECURITY;
ALTER TABLE app.marketplace_engagement_collection ENABLE ROW LEVEL SECURITY;
GRANT SELECT,INSERT ON app.marketplace_engagement_event,app.marketplace_engagement_collection TO conflumix_api_login;
CREATE POLICY api_engagement_read ON app.marketplace_engagement_event FOR SELECT TO conflumix_api_login USING(true);
CREATE POLICY api_engagement_append ON app.marketplace_engagement_event FOR INSERT TO conflumix_api_login WITH CHECK(true);
CREATE POLICY api_collection_read ON app.marketplace_engagement_collection FOR SELECT TO conflumix_api_login USING(true);
CREATE POLICY api_collection_append ON app.marketplace_engagement_collection FOR INSERT TO conflumix_api_login WITH CHECK(true);
COMMENT ON TABLE app.marketplace_engagement_event IS 'API-only prospective browsing observations, not authoritative conversions. Pseudonymous visitor keys never enter owner responses. Proposed raw retention 90 days; privileged maintenance requires separate approval.';
-- started_at is initialized on the first accepted event, not migration/application time.
COMMIT;
-- Safe recovery: disable Intelligence:EngagementEnabled. Preserve collected data;
-- do not DROP tables/replay DDL. Retention deletes/jobs are NOT authorized here.
