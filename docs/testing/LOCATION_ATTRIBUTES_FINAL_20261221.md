# Location, typed attributes and shared controls — 21 December 2026

**Verdict: NOT READY FOR COMMIT until the new authenticated acceptance below is completed.**
Source implementation, applied migrations, restricted read-only checks, public runtime checks
and builds are verified separately from authenticated business writes. No Git write was performed.

## Delivered implementation

- One nationwide geographic catalogue, aliases, provenance, reviewed memberships, legacy mappings,
  quarantined import staging, bounded search and reusable accessible selector. Public discovery
  uses canonical `locationId` URLs; existing category/price/mode filters remain independent.
- Geographic references added to existing account/address, seller/store, TROVE, RELAY, FORGE and
  HAVEN handlers. Omitted fields retain existing references; explicit changes validate active IDs.
  Public scope never silently changes a private profile, listing or delivery address.
- Descendant filtering runs before count/pagination. Remote FORGE tasks remain eligible. Approximate
  Haversine ordering is available for supported recorded settlement points in unified discovery;
  broad administrative origins are rejected and missing/broad/remote destinations remain unranked.
- Complete supplied classification mapped to the existing taxonomy: 23 TROVE, 35 RELAY and 40 FORGE
  groups; 1,479 report assignments, plus nine existing HAVEN definitions, produce 1,488 typed
  definitions. No category renamed, historical definition reactivated or legacy value rewritten.
- Shared decimal-safe scalar/choice/date/time/URL/multi-value/measurement/range/dimension validation;
  52 explicit units; precise browser attribute serialization; authorized unchanged legacy values
  retained. Existing secure domain uploads remain separate from arbitrary attribute text/URLs.
- TROVE custom category inheritance, stable authoring IDs, reusable owner-scoped category fields,
  listing-only specifications and existing variant prices/stocks now persist through the existing
  product transaction. Removed variants deactivate rather than deleting historical references.
- HAVEN matching uses explicit compatible units and known geographic evidence. Missing evidence
  does not become a confirmed match. Existing fulfillment, allocation and payment rules remain.
- Shared themed selects, searchable choices, dynamic fields and accessible confirmation/message
  dialogs reuse existing tokens. Approved marketplace shells and HAVEN sidebar/workspace CSS stay.
- Python analytical grouping separates stable locations, legacy IDs and unknown labels. Public
  scopes reach existing analytics exports. Explicit owned-need location filtering has a separate
  owner-authorized summary endpoint, retaining all-record organization dashboard semantics.

## Applied migrations

Supabase MCP project URL reverified as `https://ddjwwkhvtcmuwkjjukbk.supabase.co`.
Hosted history and current totals were read again after implementation. No migration replay.

| Version | Migration | Actual status |
| --- | --- | --- |
| 20261220181825 | shared_geography_catalogue | Applied, catalogue/import and integrity postflight verified |
| 20261220191137 | shared_geography_indexed_search | Applied, indexed search verified |
| 20261220213732 | shared_typed_attribute_metadata | Applied after rolled-back twice-applied rehearsal and original-definition checksum check |
| 20261220214925 | shared_geography_profile_write | Applied; only existing profile `location_id` column UPDATE added to the restricted role; owner RLS unchanged |

Existing address archival `20261219195149` and revised lifecycle `20261220090634` remain applied.
Lifecycle writes remain **disabled**. No business smoke-test records were created by this final pass.

Catalogue: 149,680 eligible locations, 249,693 aliases, 149,680 source records, seven regions, zero
orphan parents. Two unresolved candidates and affected descendants remain quarantined. 7,761
ambiguous same-name/parent groups remain distinct. No unsupported city-area memberships were invented.
CSV SHA256: `013be82c07a6995d0cd80a81f2784c1e84e7568b34a79e1423e4313e9ab1df81`.
The archive's original 230,008/excluded 80,326 figures cannot be independently recounted without
the original source file; the supplied 149,682 candidate rows were independently validated.

## Actual verification

| Check | Result / evidence |
| --- | --- |
| API build, final application source | PASS, zero warnings/errors; `tmp/geography-api-fifth-build.log` |
| Frontend typecheck | PASS; `tmp/geography-web-typecheck.log` |
| Frontend lint | PASS, zero errors and four existing warnings; `tmp/geography-web-lint.log` |
| Isolated frontend production build | PASS, exit 0; `tmp/geography-web-production-build.log` |
| Geography/typed attribute C# checks | PASS 4,583 assertions: 91 behavior checks plus 4,492 metadata assertions; `tmp/geography-core-tests.log` |
| Actual restricted database login, READ ONLY transaction | PASS 36 checks, including metadata permissions and recursive category inheritance; `tmp/geography-runtime-tests.log` |
| Python analytics regression, final source | PASS 210 tests, two dependency deprecation warnings; `tmp/geography-analytics-final.log` |
| Dataset/report Python checks | PASS 9 tests; `tmp/geography-python-tests.log` |
| Frontend pure component/serialization/category/import checks | PASS 31 checks; `tmp/typed-attribute-controls.log` |
| Latest API/analytics live HTTP | PASS 26 checks, including scoped public analytics, distance validation and private-summary 401 with spoofed identity header; `tmp/geography-final-http.json` |
| Earlier catalogue validation HTTP | PASS 25 checks; retained `tmp/geography-http-results.json`, not unnecessarily rerun |
| Five landing pages at five widths | PASS 25 guest cases; retained `tmp/geography-visual/results.json` |
| Updated browse/need/resource filters at five widths | PASS 25 settled guest cases, no page exceptions or API 5xx; `tmp/geographic-filters-visual/results.json` |
| Actual shared React/CSS populated controls | PASS five widths, custom choices, keyboard/focus and confirmation cancellation; `tmp/shared-controls-visual/results.json` |
| Live selector interaction | PASS five widths; retained `tmp/geography-selector/results.json` |
| Affected existing backend rules | HAVEN need 70, organization profile 25, resource 11; Shared Account 44; FORGE publisher/execution checks passed in `tmp/location-regression-*.log` |

Widths: **1920, 1440, 1024, 768 and 390 px**. Screenshot review caught an initial test weakness:
`networkidle` could precede delayed effects, so loading-only browse captures were rejected and
replaced after explicitly waiting for real results. Representative settled TROVE desktop and
HAVEN mobile screenshots and populated shared-control mobile screenshots were visually reviewed.
This is not a claim that every screenshot, private page or authenticated layout was accepted.

## Remaining acceptance and limits

- Approved automated account configuration remains unavailable; connected in-app browser bootstrap
  fails with missing `sandboxPolicy`. Independent headless Chrome verified genuine public pages
  and isolated populated controls. It did not bypass sign-in or emulate an authenticated account.
- New authenticated create/edit/publish/refresh, two-account denial, variant checkout and private
  HAVEN screen acceptance remain **unverified**, using the companion checklist. Read-only runtime
  checks and offline rules are not substitutes for those operations.
- A lifecycle regression attempt could not open a socket inside the sandbox (10013); no lifecycle
  write or failed-security bypass occurred. Lifecycle activation remains outside this acceptance.
- GeoNames coverage is not exhaustive or officially certified. City membership is limited to
  source-supported/reviewed edges. Missing legacy locations are not assigned by name.
- No fabricated option catalogues: descriptive fields without approved closed lists are explicitly
  extensible. Protected IDs/statuses/files retain their established domain-specific controls.
  Conditional requirements use existing approved workflow rules; no speculative business dependency
  was invented from an ambiguous report recommendation.
- Public attribute facets retain their existing exact-value filtering contracts. HAVEN normalized
  minimum/maximum measurement matching is implemented; a general public cross-category normalized
  numeric-range query interface is not claimed as implemented.
- Owned-need charts follow the explicit geographic selection, not every client-side title/category/
  urgency/status list filter. Organization Overview retains its established all-record scope.
- Existing four lint warnings and two Python dependency deprecation warnings remain. Build warns
  about the existing root/app lockfiles; neither lockfile was removed.
- Only disposable staging batches generated by this work were removed (~74 MiB). Source, user
  files, dependencies, test fixtures and backups were preserved. Production verification uses an
  isolated output with cache disabled to avoid overwriting the running web build.

## Handover references

- [Authenticated acceptance](LOCATION_ATTRIBUTES_MANUAL_ACCEPTANCE_20261221.md)
- [Coverage and preserved contexts](LOCATION_ATTRIBUTES_COVERAGE_20261221.md)
- [Typed metadata and compatibility](../database/SHARED_TYPED_ATTRIBUTES.md)
- [DSA evidence](../dsa/SHARED_GEOGRAPHY_ATTRIBUTES.md)
- Exact changed/untracked working-tree paths: `LOCATION_ATTRIBUTES_CHANGED_FILES_20261221.json`
  (working-tree snapshot, not a claim that pre-existing files were all authored in this pass).

Latest healthy services are intentionally left available for manual acceptance on web 3000,
API 5000 and analytics 8000. Final process/health details are recorded in the checkpoint below.
No commit, push, stage, remote Git operation, database reset or lifecycle activation was performed.
