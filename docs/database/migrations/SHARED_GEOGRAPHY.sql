-- Approved additive nationwide catalogue. No existing record is remapped.
-- Apply once through Supabase MCP; catalogue publication is a separate atomic step.
CREATE TABLE ref.geo_import_run (
 id uuid PRIMARY KEY DEFAULT gen_random_uuid(), version text NOT NULL UNIQUE,
 checksum text NOT NULL CHECK(checksum ~ '^[0-9a-f]{64}$'),
 expected_count integer NOT NULL CHECK(expected_count>0),
 state text NOT NULL DEFAULT 'staging' CHECK(state IN ('staging','published','failed')),
 manifest jsonb NOT NULL, created_at timestamptz NOT NULL DEFAULT now(), published_at timestamptz
);
CREATE TABLE ref.geo_stage (
 run_id uuid NOT NULL REFERENCES ref.geo_import_run(id),
 id uuid NOT NULL, payload jsonb NOT NULL CHECK(jsonb_typeof(payload)='object' AND id=(payload->>'id')::uuid),
 PRIMARY KEY(run_id,id)
);
CREATE INDEX geo_stage_parent ON ref.geo_stage(run_id,((nullif(payload->>'parent_id',''))::uuid));
CREATE INDEX geo_stage_region ON ref.geo_stage(run_id,(payload->>'feature_code'),(payload->>'region_code'));
CREATE TABLE ref.geo_location (
 id uuid PRIMARY KEY, admin_parent_id uuid REFERENCES ref.geo_location(id) DEFERRABLE INITIALLY DEFERRED,
 region_id uuid REFERENCES ref.geo_location(id) DEFERRABLE INITIALLY DEFERRED,
 name text NOT NULL CHECK(length(name) BETWEEN 1 AND 200), normalized_name text NOT NULL,
 type text NOT NULL, feature_code text NOT NULL, region_code text,
 latitude double precision CHECK(latitude BETWEEN -90 AND 90),
 longitude double precision CHECK(longitude BETWEEN -180 AND 180),
 population bigint CHECK(population>=0), status text NOT NULL DEFAULT 'active' CHECK(status IN ('active','review','retired')),
 source_run_id uuid NOT NULL REFERENCES ref.geo_import_run(id),
 CHECK(id IS DISTINCT FROM admin_parent_id), CHECK((latitude IS NULL)=(longitude IS NULL))
);
CREATE TABLE ref.geo_source (
 location_id uuid NOT NULL REFERENCES ref.geo_location(id),provider text NOT NULL,
 external_id text NOT NULL,source_version text NOT NULL,evidence jsonb NOT NULL,license text NOT NULL,
 PRIMARY KEY(provider,external_id), UNIQUE(location_id,provider)
);
CREATE TABLE ref.geo_alias (
 location_id uuid NOT NULL REFERENCES ref.geo_location(id),alias text NOT NULL,
 normalized_alias text NOT NULL,language text,PRIMARY KEY(location_id,normalized_alias)
);
CREATE TABLE ref.geo_membership (
 scope_id uuid NOT NULL REFERENCES ref.geo_location(id),member_id uuid NOT NULL REFERENCES ref.geo_location(id),
 relation_type text NOT NULL CHECK(relation_type IN ('marketplace','administrative')),
 evidence jsonb NOT NULL CHECK(jsonb_typeof(evidence)='object' AND evidence<>'{}'::jsonb),
 review_status text NOT NULL CHECK(review_status IN ('review','approved','rejected')),
 PRIMARY KEY(scope_id,member_id,relation_type),CHECK(scope_id<>member_id)
);
CREATE TABLE ref.geo_legacy_mapping (
 locality_id uuid PRIMARY KEY REFERENCES ref.locality(id),location_id uuid NOT NULL REFERENCES ref.geo_location(id),
 evidence jsonb NOT NULL CHECK(evidence<>'{}'::jsonb),reviewed_at timestamptz NOT NULL,
 reviewed_by text NOT NULL
);
CREATE INDEX geo_location_parent ON ref.geo_location(admin_parent_id,id);
CREATE INDEX geo_location_region ON ref.geo_location(region_id,id);
CREATE INDEX geo_location_name_prefix ON ref.geo_location(normalized_name text_pattern_ops,id);
CREATE INDEX geo_alias_prefix ON ref.geo_alias(normalized_alias text_pattern_ops,location_id);
CREATE INDEX geo_member_reverse ON ref.geo_membership(member_id,scope_id) WHERE review_status='approved';

-- Traversal deliberately does not equate a district and a city. Marketplace
-- edges require evidence and approval; inferred admin links remain labelled.
CREATE FUNCTION ref.geo_descendants(scope uuid) RETURNS TABLE(id uuid)
LANGUAGE sql STABLE SET search_path=pg_catalog,ref AS $$
 WITH RECURSIVE scope_nodes(id) AS (
  SELECT g.id FROM ref.geo_location g WHERE g.id=scope AND g.status='active'
  UNION
  SELECT child.id FROM scope_nodes s JOIN LATERAL (
   SELECT g.id FROM ref.geo_location g WHERE g.admin_parent_id=s.id AND g.status='active'
   UNION
   SELECT m.member_id FROM ref.geo_membership m JOIN ref.geo_location g ON g.id=m.member_id
   WHERE m.scope_id=s.id AND m.review_status='approved' AND g.status='active'
  ) child ON true
 ) SELECT s.id FROM scope_nodes s
$$;

CREATE FUNCTION ref.geo_validate_edges() RETURNS trigger LANGUAGE plpgsql
SET search_path=pg_catalog,ref AS $$
BEGIN
 -- Serialize maintainer hierarchy edits, including cross-edge cycles.
 PERFORM pg_advisory_xact_lock(731260121);
 IF TG_TABLE_NAME='geo_membership' THEN
  IF NEW.review_status='approved' AND EXISTS(SELECT 1 FROM ref.geo_descendants(NEW.member_id) d WHERE d.id=NEW.scope_id)
   THEN RAISE EXCEPTION 'Geographic membership cycle' USING ERRCODE='23514'; END IF;
 ELSE
  IF NEW.admin_parent_id IS NOT NULL AND EXISTS(SELECT 1 FROM ref.geo_descendants(NEW.id) d WHERE d.id=NEW.admin_parent_id)
   THEN RAISE EXCEPTION 'Geographic parent cycle' USING ERRCODE='23514'; END IF;
 END IF;
 RETURN NEW;
END $$;
CREATE TRIGGER geo_membership_guard BEFORE INSERT OR UPDATE ON ref.geo_membership
FOR EACH ROW EXECUTE FUNCTION ref.geo_validate_edges();
-- Bulk importer validates the entire staging graph before publication. Subsequent
-- parent changes also go through the guarded maintenance path below.
CREATE TRIGGER geo_parent_guard BEFORE UPDATE OF admin_parent_id ON ref.geo_location
FOR EACH ROW WHEN(OLD.admin_parent_id IS DISTINCT FROM NEW.admin_parent_id) EXECUTE FUNCTION ref.geo_validate_edges();

CREATE FUNCTION ref.geo_publish(run uuid) RETURNS integer LANGUAGE plpgsql
SET search_path=pg_catalog,ref AS $$
DECLARE expected integer; actual integer; prior text;
BEGIN
 PERFORM pg_advisory_xact_lock(731260121);
 SELECT expected_count,state INTO STRICT expected,prior FROM ref.geo_import_run WHERE id=run FOR UPDATE;
 IF prior='published' THEN RETURN (SELECT count(*) FROM ref.geo_location WHERE source_run_id=run); END IF;
 IF prior<>'staging' THEN RAISE EXCEPTION 'Import is not staging'; END IF;
 SELECT count(*) INTO actual FROM ref.geo_stage WHERE run_id=run;
 IF actual<>expected THEN RAISE EXCEPTION 'Incomplete geographic import: % / %',actual,expected; END IF;
 IF EXISTS(SELECT 1 FROM ref.geo_stage WHERE run_id=run AND id<>extensions.uuid_generate_v5('6ba7b811-9dad-11d1-80b4-00c04fd430c8'::uuid,'https://www.geonames.org/'||(payload->>'geonames_id')))
 THEN RAISE EXCEPTION 'Unstable source identifier'; END IF;
 IF (SELECT count(*) FROM ref.geo_stage WHERE run_id=run AND payload->>'feature_code'='ADM1')<>7 OR
    (SELECT count(*) FROM ref.geo_stage WHERE run_id=run AND payload->>'feature_code'='PCLI')<>1
 THEN RAISE EXCEPTION 'Country/region structure invalid'; END IF;
 IF EXISTS(SELECT 1 FROM ref.geo_stage s WHERE s.run_id=run AND nullif(s.payload->>'parent_id','') IS NOT NULL
  AND NOT EXISTS(SELECT 1 FROM ref.geo_stage p WHERE p.run_id=run AND p.id=(s.payload->>'parent_id')::uuid))
 THEN RAISE EXCEPTION 'Unresolved parent'; END IF;
 -- Topological peeling uses indexed parent checks over hierarchy-depth rounds.
 -- The temporary set is private to this import transaction.
 CREATE TEMP TABLE geo_validated(id uuid PRIMARY KEY) ON COMMIT DROP;
 INSERT INTO geo_validated SELECT id FROM ref.geo_stage WHERE run_id=run AND nullif(payload->>'parent_id','') IS NULL AND payload->>'feature_code'='PCLI';
 LOOP
  INSERT INTO geo_validated SELECT s.id FROM ref.geo_stage s JOIN geo_validated v ON v.id=(nullif(s.payload->>'parent_id',''))::uuid
   WHERE s.run_id=run ON CONFLICT DO NOTHING;
  EXIT WHEN NOT FOUND;
 END LOOP;
 IF (SELECT count(*) FROM geo_validated)<>expected THEN RAISE EXCEPTION 'Cycle or disconnected hierarchy'; END IF;
 IF EXISTS(SELECT 1 FROM ref.geo_stage s JOIN ref.geo_stage p ON p.run_id=s.run_id AND p.id=(nullif(s.payload->>'parent_id',''))::uuid
  WHERE s.run_id=run AND p.payload->>'feature_code'<>'PCLI' AND s.payload->>'region_code' IS DISTINCT FROM p.payload->>'region_code')
 THEN RAISE EXCEPTION 'Region mismatch'; END IF;
 INSERT INTO ref.geo_location(id,admin_parent_id,region_id,name,normalized_name,type,feature_code,region_code,latitude,longitude,population,source_run_id)
 SELECT s.id,(nullif(s.payload->>'parent_id',''))::uuid,
  (SELECT r.id FROM ref.geo_stage r WHERE r.run_id=run AND r.payload->>'feature_code'='ADM1' AND r.payload->>'region_code'=s.payload->>'region_code'),
  s.payload->>'name',s.payload->>'normalized_name',s.payload->>'type',s.payload->>'feature_code',s.payload->>'region_code',
  (s.payload->>'latitude')::double precision,(s.payload->>'longitude')::double precision,(nullif(s.payload->>'population',''))::bigint,run
 FROM ref.geo_stage s WHERE s.run_id=run
 ON CONFLICT(id) DO UPDATE SET name=excluded.name,normalized_name=excluded.normalized_name,latitude=excluded.latitude,
 longitude=excluded.longitude,population=excluded.population,source_run_id=excluded.source_run_id
 WHERE ref.geo_location.admin_parent_id IS NOT DISTINCT FROM excluded.admin_parent_id AND ref.geo_location.feature_code=excluded.feature_code;
 IF (SELECT count(*) FROM ref.geo_location WHERE source_run_id=run)<>expected THEN RAISE EXCEPTION 'Existing hierarchy requires reviewed update'; END IF;
 INSERT INTO ref.geo_source SELECT s.id,'geonames',s.payload->>'geonames_id',r.version,
  jsonb_build_object('parentBasis',s.payload->>'parent_status','modifiedDate',s.payload->>'modified_date'),'CC-BY-4.0'
 FROM ref.geo_stage s JOIN ref.geo_import_run r ON r.id=s.run_id WHERE s.run_id=run
 ON CONFLICT(provider,external_id) DO UPDATE SET source_version=excluded.source_version,evidence=excluded.evidence;
 INSERT INTO ref.geo_alias(location_id,alias,normalized_alias)
 SELECT s.id,a->>'name',a->>'normalized' FROM ref.geo_stage s CROSS JOIN LATERAL jsonb_array_elements(s.payload->'aliases') a
 WHERE s.run_id=run ON CONFLICT DO NOTHING;
 UPDATE ref.geo_import_run SET state='published',published_at=now() WHERE id=run;
 RETURN actual;
END $$;

-- Additive nullable geographic references; legacy IDs/text stay unchanged.
DO $$ DECLARE tab text; BEGIN
 FOREACH tab IN ARRAY ARRAY['product_listing','reuse_listing','task','donation_need','donation_resource','store','organization','haven_organization_profile','user_profile','user_address','forge_role_profile','donation_handover'] LOOP
  EXECUTE format('ALTER TABLE app.%I ADD COLUMN location_id uuid REFERENCES ref.geo_location(id)',tab);
  EXECUTE format('CREATE INDEX %I ON app.%I(location_id) WHERE location_id IS NOT NULL','geo_'||tab,tab);
 END LOOP;
END $$;

DO $$ DECLARE tab text; BEGIN
 FOREACH tab IN ARRAY ARRAY['geo_import_run','geo_stage','geo_location','geo_source','geo_alias','geo_membership','geo_legacy_mapping'] LOOP
  EXECUTE format('REVOKE ALL ON ref.%I FROM PUBLIC,anon,authenticated,conflumix_app,conflumix_api_login',tab);
  EXECUTE format('ALTER TABLE ref.%I ENABLE ROW LEVEL SECURITY',tab);
 END LOOP;
 FOREACH tab IN ARRAY ARRAY['geo_location','geo_source','geo_alias','geo_membership','geo_legacy_mapping'] LOOP
  EXECUTE format('GRANT SELECT ON ref.%I TO conflumix_api_login',tab);
  EXECUTE format('CREATE POLICY geo_runtime_read ON ref.%I FOR SELECT TO conflumix_api_login USING (true)',tab);
 END LOOP;
END $$;
REVOKE ALL ON FUNCTION ref.geo_descendants(uuid),ref.geo_publish(uuid),ref.geo_validate_edges() FROM PUBLIC,anon,authenticated,conflumix_app,conflumix_api_login;
GRANT EXECUTE ON FUNCTION ref.geo_descendants(uuid) TO conflumix_api_login;
