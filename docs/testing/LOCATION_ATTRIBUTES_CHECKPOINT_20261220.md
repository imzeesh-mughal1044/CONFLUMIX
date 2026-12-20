# Location / attributes / controls implementation checkpoint

Implementation is ongoing on `feature/shared-location-attributes-ui`. Preserve all existing untracked work. No Git write. BE-SHR-05 writes stay disabled and are owned by Zeeshan.

## Sources and verified preparation

The user-approved master directive supersedes the older migration-approval requirement. Project is `ddjwwkhvtcmuwkjjukbk`; Supabase MCP connectivity verified. Read location blueprint/archive and inspected classification report. Static inventory: 23 TROVE, 35 RELAY, 40 FORGE classifications, 1,211 report attribute rows; 147 location, 76 attribute, 74 dropdown and 175 feedback source consumers. Machine-readable occurrence inventory is `LOCATION_ATTRIBUTE_UI_COVERAGE_20261220.json`; it is not acceptance coverage.

Candidate ZIP has149,682 unique IDs, seven ADM1 regions, two unresolved roots quarantined,149,680 structurally eligible records and7,761 same-name/same-parent review groups. Names are never merged. The230,008 original/80,326 excluded figures are supplied provenance: the archive contains the candidate CSV, not the full original extract, so original-source counts cannot independently be re-counted here.

CSV SHA256: `013be82c07a6995d0cd80a81f2784c1e84e7568b34a79e1423e4313e9ab1df81`. Import version `geonames-pk-013be82c07a6995d`. All candidate data stays under ignored `tmp/geography-import`; it is not bundled into the frontend. GeoNames CC BY4.0 attribution retained. Inferred administrative links are not verified city-area membership.

## Applied migration and in-progress import

Applied **20261220181825_shared_geography_catalogue** after hosted migration/schema/default-ACL/Storage policy preflight. Canonical SQL is in `supabase/migrations/`; review source is `docs/database/migrations/SHARED_GEOGRAPHY.sql`. It adds geography, staging/import/provenance/alias/reviewed membership/legacy mapping structures, indexed adjacency, bounded traversal and guarded atomic publication; nullable geographic references on existing domain records preserve every legacy field/reference.

Hosted postflight: new tables have RLS; anon/authenticated lack table access; restricted API login can read public catalogue structures but cannot insert/import/publish or read staging. No role membership, TLS, existing RLS or Storage policy was weakened.

Staging and publication are complete: all200 batches/149,680 eligible records published.
See the verified continuation below; this replaces the intermediate staging instructions.
Never replay publication/import or apply either migration again as routine verification.

## Source implementation so far

- `LocationEndpoints.cs`: bounded, parameterized public regions/search/detail/children APIs, deterministic ties, literal wildcards, Unicode casefold matching importer, breadcrumbs, unknown/retired recovery. Builds passed before typed-validator addition.
- `GeographicScope.cs` and existing TROVE/RELAY/FORGE/HAVEN need readers: backend scope predicates before pagination, remote FORGE preserved. Unified discovery forwards canonical location scope. HAVEN unknown-location validation/resource-reader integration still needs completion and tests.
- New typed location client/selector: draft/applied separation, hierarchical navigation, search debounce/cancellation, native modal focus, Apply/Clear, attribution and scoped theme CSS.
- Header/home/search/unified discovery connected to `locationId`; arbitrary DHA default removed. Existing authored shells/sidebar/CSS preserved. Baseline source copies in ignored `tmp/location-ui-baseline`; full visual baseline/acceptance is still outstanding.
- `TypedAttributes.cs`: validator and decimal normalization core prepared; NOT yet connected to domain persistence or seeded attribute metadata. Never claim full attribute integration.
- Offline candidate validator and five unit tests pass. New geography/typed-value console tests prepared; restore initially sandbox-blocked and rerun with execution permission.

## Outstanding work

Finish staging/publication and hosted integrity tests; API/read-only runtime/selector validation; all remaining location writer/reader/dashboard/analytics consumers; legacy reviewed mapping with no fabricated links; distance ordering. Finish shared typed metadata, report-to-existing hierarchy mapping (FORGE has10 parent groups with child classifications; do not add40 duplicate parents), controlled choices/units, existing/custom inheritance/persistence, all four domain handlers, discovery and matching comparisons. Finish shared controls/feedback integration, DSA/flow/security/data-science documentation, all required build/lint/responsive/authenticated regression. No final readiness claim. Do not replay prior migrations or activate lifecycle writes.


## Verified continuation - 21 December

Publication completed:149,680 locations,249,693 aliases,149,680 provenance rows,zero orphans,seven regions andzero invented marketplace memberships. Idempotent publication returned149,680. Hosted rollback exercised publication/idempotency/cycle/membership/coordinate/population checks;zero test runs/locations retained. Migration20261220191137_shared_geography_indexed_search adds indexes using existing pg_trgm plus narrowly scoped new location_id column permissions for unchanged HAVEN owner handlers. Measured Lahore contains/alias lookup improved from4291.902ms to29.929ms on the reported query; not a system-wide p95 claim.

40 offline C# geography/typed-value checks pass. Shared select wrapper connected to72 components; native feedback calls in29 components now use queued accessible confirmations/prompts/messages, preserving existing handlers. Root FeedbackProvider added. Profile and HAVEN need selector integration is in source; profile/resource/task/need backend geographic writes use existing transactions and explicit clear flags (old clients preserve stored geography). Remaining writers/readers/integration and full visual/authenticated acceptance still outstanding. Latest full frontend typecheck before these last writer/form edits passed; fresh lint/production build running.


Resource checkpoint: C: reached180MiB free. Removed only200 verified session-generated, already-published SQL staging batch files (~74MiB); manifest, quarantine/review evidence, source archive, source files, dependencies and all pre-existing backups retained. Batches can be regenerated with tools/prepare_geography_import.py if needed. No production build pass claimed; additional disk space requested. Current app is a dev server PID8292/parent12252, not a standalone server. Do not remove its active development caches.


## Continuation evidence — 21 December, second integration pass

- Actual Supabase URL reverified: https://ddjwwkhvtcmuwkjjukbk.supabase.co.
- Hosted read-only column ACL preflight: restricted login has required select/insert/update on new
  location_id for product_listing,reuse_listing,task,user_profile,user_address,donation_need/resource.
- Public scoped clients now refresh when header/browser URL locationId changes. GeographicLink
  preserves scope only on existing public discovery destinations; never into write payloads.
- New TROVE discovery analytics SQL geographic predicate executes before its bounded record export
  to Python. FORGE analytics reuse its scoped filter builder. Need/resource private management
  remains independently owned, never scoped by ambient header selection.
- Selector detail fetches cancel on scope changes; Apply waits for matching details. Administrative
  view is honored separately from evidence-reviewed marketplace children. Control characters rejected.
- Actual HTTP:25/25 PASS;44/44 offline checks PASS; fresh frontend typecheck exit0.
  Files: tmp/geography-http-results.json, geography-core-tests.log, geography-web-typecheck.log.
- Guest live checks25/25 PASS (five landings × five widths), plus real Punjab Apply and navigation.
  First screenshots caught only loading content; those were rejected as populated evidence.
  Test now requires actual category tiles before screenshots. Reviewed representative settled
  TROVE desktop, RELAY/HAVEN mobile, and applied HAVEN scope screenshots. This is not authenticated
  account/workspace testing or a claim all screenshots were manually reviewed.
- In-app browser could not bootstrap: tool transport reports missing sandboxPolicy. Existing
  repository headless Playwright setup was used for the guest checks, with business writes blocked.
- API live PID1088 uses tmp/geography-api/Conflumix.Api.dll. A later rebuild to that occupied Windows
  output hit file locking. Separate tmp/geography-api-next build passed0 warnings/errors. New address
  handlers, latest provenance optimization and AttributeContract are not yet reloaded to live API.
- Free space recovered to about1.45GiB at the last read; its cause is unknown. Only our74MiB completed
  staging batches were removed by this task. Production build remains unverified.

Next: complete metadata/value integration and controlled options without rewriting legacy values;
remaining store/org/profile/handover geography, matching/analytics, performance/DSA documentation;
fresh isolated API build/reload and targeted tests; lint, production build, full responsive/authenticated
regression. Keep lifecycle writes disabled; preserve all older untracked files. No final readiness.

## Continuation evidence — typed metadata, 21 December 2026

- Supabase project reverified; approved migration `20261220213732_shared_typed_attribute_metadata`
  applied after transactional rehearsal, duplicate application and unchanged original-shape checksum.
- Complete report compiler now reuses active RELAY explanatory-label equivalents: 1,479 report
  assignments map to 1,234 existing definitions plus245 missing; nine existing HAVEN fields included.
  1,488 typed definitions across the four modes; 1,517 total definitions; zero inactive typed rows.
  No operational records, grants, RLS, lifecycle activation or existing required flags were changed.
- API live PID11752, tmp/geography-api-third/Conflumix.Api.dll; lifecycle disabled. Web3000 owner6900,
  analytics8000 owner6268. API build0 warnings/errors; frontend typecheck passed before the most
  recent dimension-control edits; fresh final checks still required.
- 4,561 offline C# assertions passed, including every metadata contract/unit and owner-snapshot
  compatibility. 23 controlled frontend assertions passed. Five changed public endpoint queries
  returned HTTP200; HAVEN options returned1,248 typed visible attributes (FORGE is separately scoped).
- New actual change groups: RELAY typed API/UI and personal/professional metadata; HAVEN need/resource
  typed JSONB contracts; FORGE typed categoryFields and actual label/legacy-key mapping; numeric
  wire precision; exact saved legacy representation; public product/reuse captions.
- Outstanding: matching requirement typed controls/server validation; geographic store/org/FORGE
  profiles/handover integration; stable-ID analytic grouping; final regressions/docs and genuine
  authenticated persistence acceptance. No final readiness claim.
