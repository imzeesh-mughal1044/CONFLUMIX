-- Measured initial contains-name/alias lookup scanned both catalogues (~4.29s).
-- Reuse existing pg_trgm; do not install a new extension or change old indexes.
CREATE INDEX geo_location_name_trgm ON ref.geo_location USING gin(normalized_name public.gin_trgm_ops);
CREATE INDEX geo_alias_name_trgm ON ref.geo_alias USING gin(normalized_alias public.gin_trgm_ops);
CREATE INDEX geo_location_import ON ref.geo_location(source_run_id);
-- These HAVEN tables use column grants. New fields follow their unchanged owner
-- RLS/authorized handlers; no existing protected column receives new privileges.
GRANT SELECT(location_id),INSERT(location_id),UPDATE(location_id)
 ON app.donation_need,app.donation_resource TO conflumix_api_login;
ANALYZE ref.geo_location;
ANALYZE ref.geo_alias;
