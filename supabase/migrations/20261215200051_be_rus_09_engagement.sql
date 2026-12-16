-- Prospective authenticated RELAY engagement. No historical events are inferred.
CREATE TABLE app.reuse_engagement_event (
    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    listing_id uuid NOT NULL REFERENCES app.reuse_listing(id) ON DELETE RESTRICT,
    actor_user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    event_type text NOT NULL CHECK (event_type IN ('view','cart_add','checkout_start')),
    occurred_at timestamptz NOT NULL DEFAULT now(),
    event_day date NOT NULL DEFAULT (now() AT TIME ZONE 'UTC')::date,
    CONSTRAINT uq_reuse_engagement_daily UNIQUE (listing_id,actor_user_id,event_type,event_day)
);
CREATE INDEX idx_reuse_engagement_listing_time ON app.reuse_engagement_event(listing_id,occurred_at DESC);
REVOKE ALL ON app.reuse_engagement_event FROM PUBLIC,anon,authenticated,service_role,conflumix_app;
GRANT SELECT,INSERT ON app.reuse_engagement_event TO conflumix_api_login;
GRANT SELECT ON app.reuse_engagement_event TO conflumix_analytics;
COMMENT ON TABLE app.reuse_engagement_event IS 'Server-recorded authenticated RELAY engagement, deduplicated per actor/listing/type/UTC day. Private actor IDs never enter seller analytics responses.';
