-- Proposed Publisher task custom-skill storage. Apply only after lead approval.
-- Existing reference skills, Solver profiles and their declarations are untouched.
CREATE TABLE app.task_custom_skill (
    task_id uuid NOT NULL REFERENCES app.task(id) ON DELETE CASCADE,
    name text NOT NULL CHECK (char_length(name) BETWEEN 1 AND 100 AND name = btrim(name)),
    normalized_name text GENERATED ALWAYS AS (lower(regexp_replace(btrim(name), '\s+', ' ', 'g'))) STORED,
    PRIMARY KEY (task_id, normalized_name)
);
REVOKE ALL ON app.task_custom_skill FROM PUBLIC, anon, authenticated;
GRANT SELECT, INSERT, UPDATE, DELETE ON app.task_custom_skill TO conflumix_app;

-- Unified read model; the API still scopes every query by visibility/participant.
CREATE VIEW app.task_required_skill WITH (security_invoker = true) AS
SELECT ts.task_id, s.id AS skill_id, s.id::text AS id, s.name, s.slug, 'ref:' || s.id::text AS skill_key,
       lower(regexp_replace(btrim(s.name), '\s+', ' ', 'g')) AS normalized_name, false AS is_custom
FROM app.task_skill ts JOIN ref.skill s ON s.id = ts.skill_id
UNION ALL
SELECT task_id, NULL::uuid, 'custom:' || normalized_name, name, 'custom:' || normalized_name,
       'custom:' || normalized_name, normalized_name, true
FROM app.task_custom_skill;
REVOKE ALL ON app.task_required_skill FROM PUBLIC, anon, authenticated;
GRANT SELECT ON app.task_required_skill TO conflumix_app;
