# RELAY resale intelligence verification and manual acceptance

25 December 2026 · Prompt03 · [Implementation, sources, methods and thresholds](../data-science/RELAY_RESALE_INTELLIGENCE.md). Source implementation is complete; final executed evidence is recorded in the completion addendum below. Manual project-lead acceptance is separate from automated checks.

## Scope and preservation

Started from clean `feature/trove-commercial-intelligence`, HEAD10bd930. No Git write, deployment, migration, privilege expansion, lifecycle activation, payment/refund, account creation/reset, organization/shop membership change, stock mutation or synthetic production event/offer/contact/sale submission. Existing approved account configuration was read privately; credentials are not included in reports. The browser's real trusted QA visits are prospective activity and are not represented as historical customer demand. Artificial populated examples exist only in labeled local fixtures.

Professional account ownership verified: `ravianzeeshan036@gmail.com`, LaptopZ,13 owned listings. Community account ownership verified: `rehan1159ravian@gmail.com`, two directly owned listings. Initial hosted source inspection:15 RELAY listings total. Initial matching Professional commercial response:1 completed direct order with matching sandbox_confirmed payment,1unit, Rs28,000 eligible merchandise in the existing Sandbox record; this is not evidence of live bank settlement;2accepted agreements,3threads in the default creation-period cohort,1pending. Community owner-reported sold snapshot0. These observations are dated evidence, not seeded or guaranteed future totals.

## Executed checks and remaining limits

| Check | Evidence / outcome |
| --- | --- |
| Final API build | Isolated `dotnet build ... -o tmp/relay-intelligence-api-final`:0warnings/0errors. |
| C# policy/cohort tests | `tests/backend/RelayResale.Tests`:19 isolated assertions; valid/invalid filter sets, full specification equality, SI versus binary units, package distinctions, unknown/null/invalid rejection. |
| Python focused numerical/regression tests |41passed: new resale adapter plus benchmark, existing seller and advanced-seller modules. No complete unrelated suite replay. |
| Academic plots | `demo_relay_resale.py`: labeled isolated histogram/boxplot and JSON under ignored `tmp/relay-resale-demo`. No source/customer or historical activity fabrication. |
| Real-account HTTP |48read-only checks in `relay_resale_readonly.py before`: both owner200, anonymous401, foreign listing404, ineligible/cross-account403/404, invalid/duplicate filters400, concurrent reads, aggregate/per-listing/save reconciliation, geographic suppression and no private identity/contact fields. Final restart run is recorded below. |
| Frontend lint | Full direct ESLint invocation:0errors,5existing warnings in reviews-page, resource-preview, product-browser, reuse-browser and listing-management. New effect-state errors found during development were corrected. |
| Production frontend build | Isolated `CONFLUMIX_VERIFY_BUILD=1`: successful compilation, TypeScript and121generated static pages. Final exit and independent typecheck are recorded below. Development output remains separate. |
| Browser | Earlier58-check live responsive pass passed; final expanded five-width, persistence and isolated UI results are recorded below. Screenshots in ignored `.tmp/relay-intelligence`; selected sanitized machine-readable evidence is retained beside this report. |
| Hosted schema/security | Restricted read-only schema, constraints, indexes, default ACL and Storage policy catalog inspected. Shared event/collection runtime SELECT/INSERT only; browser/analytics roles have no direct access. No grants changed. |
| Hosted migration history | MCP transport unavailable. Existing WSL Supabase CLI identified projectddjwwkhvtcmuwkjjukbk, but list command returned403 missing`database_write`; restricted runtime has no history-schema usage. No bypass. Accepted20261224172243 not replayed; no migration needed/applied in this group. |

Transient development failures are not counted as passes: first browser snapshots captured access/loading states and were recaptured after authenticated content; two added Unicode strings exposed an encoding/line-ending issue, corrected to UTF-8/LF; a browser image-link click was covered by existing card content, so QA uses the visible title link; a section screenshot raced React navigation and was changed to await the actual URL/heading. A service restart was correctly refused when a string conversion lost manifest UTC precision; no process stopped until its identity matched. Interrupted/suspended browser attempts are superseded only by the final successful runs below.

Unverified or unavailable: no second active Professional RELAY shop for an active-seller-versus-active-seller live case; real cross-role/account isolation is tested using the two approved accounts. Genuine benchmark/controlled-condition/matrix samples do not reach declared thresholds; populated visuals are fixture-only. No Community immutable sold timestamp or actual sold price, contact-channel history, external conversations, linked purchase/contact visitor funnel, unsave history, profit, environmental impact or visitor geography is claimed. No Docker/container execution, production deployment/host quota, OS-background visibility or load-capacity test is claimed. Existing shared event concurrency acceptance remains authoritative; this group adds concurrent read acceptance and genuine refresh/server dedup checks, without replaying unrelated migration tests.

## Exact manual walkthrough

Use two separate browser profiles or a normal and private window so accounts remain independent. Sign in with existing passwords; do not reset or create accounts. If a browser tab has an old error overlay, reload after the services are healthy.

1. **Professional owner:** open `http://localhost:3000/auth/login?next=%2Fdashboard%2Freuse%2Fanalytics%3Fsection%3Daudience` and use `ravianzeeshan036@gmail.com`. Confirm the persistent RELAY Seller Center shows LaptopZ. Navigation: Shop Manager → RELAY → Seller Analytics → Audience & Engagement. Direct URL: `http://localhost:3000/dashboard/reuse/analytics?section=audience`.
2. **Community owner:** in the second profile open `http://localhost:3000/auth/login?next=%2Faccount%2Freuse%2Flistings`; use `rehan1159ravian@gmail.com`. My Listings → Listing Engagement leads to `http://localhost:3000/account/reuse/listings/analytics?section=audience`. Ordinary account access is sufficient. No Professional onboarding, checkout, revenue or offer tabs should appear here.
3. **Real Professional listing:** Dell Latitude5420, ID`2050474c-2857-5167-af6f-8dd2bb0e0cfa`, public `http://localhost:3000/reuse/2050474c-2857-5167-af6f-8dd2bb0e0cfa`. Use the Community account as the independent visitor. Browse `http://localhost:3000/reuse/browse`, find Dell Latitude5420 and keep at least half its card visible for over1second. Click its **title**, then wait for the detail and a few seconds for the queue. Do not add to cart, negotiate or purchase.
4. Refresh the LaptopZ owner report. Outside an existing matching fixed30minute window, expect one qualified impression, click and detail view for this actual path. CTR uses the linked click/impression, not all detail views. A repeated authenticated exposure may correctly deduplicate; later independent clicks use5second buckets. Do not expect every refresh to create another view.
5. **Real Community listing:** Lenovo Core i5 2nd gen4/400GB(HDD) and front camera, ID`3dbcc1fb-d6c0-4e7c-9b75-3e65f569b07a`, public `http://localhost:3000/reuse/3dbcc1fb-d6c0-4e7c-9b75-3e65f569b07a`. Use the LaptopZ account as the independent visitor. Browse `http://localhost:3000/reuse/community`, expose that card and click its title. Refresh the Community owner report; the same qualification/dedup rules apply, scoped only to Community items.
6. A second existing Community item is Lenovo ThinkPadT480 Laptop–16GB RAM,512GB SSD [HAVEN-COMM-DEMO-04], ID`615baf07-f8f5-54bb-806f-a6b1042e77d6`, URL`http://localhost:3000/reuse/615baf07-f8f5-54bb-806f-a6b1042e77d6`. Preserve it and its HAVEN integration; listing visibility does not establish a donation receipt.
7. In either report use **Search listings**, sort controls and5/10/20rows. More performance details exposes unique viewers, retained/current saves and contact starts; Professional also exposes eligible orders, available quantity and descriptive stock coverage. Click the listing name or View Performance. Direct owner drill-down URLs are `http://localhost:3000/dashboard/reuse/analytics?section=audience&listingId=2050474c-2857-5167-af6f-8dd2bb0e0cfa` and `http://localhost:3000/account/reuse/listings/analytics?section=audience&listingId=3dbcc1fb-d6c0-4e7c-9b75-3e65f569b07a`.
8. **Owner exclusion:** note the selected item's totals; in that same owner's profile open its public detail, wait, then refresh its owner report. Authenticated self-visits must not increase its impression/click/view/contact totals. A signed-out owner cannot be identified as the owner; this limitation is explicit.
9. **Anonymous/direct:** use a fresh private window, open either public detail URL directly and wait. Its owner report should show a detail view and a new identifiable browser when outside matching dedup history; direct access does not invent an impression or linked CTR click. Refresh the public page in that same window: same-window view and identity should deduplicate. Separate browsers are identifiers, not proof of separate humans.
10. **Contact without an unwanted message:** on the Community detail, independently click Contact on WhatsApp only if you intend to inspect the destination; close the destination without pressing Send. Never call or send email during QA. This records a contact-button action only. Automated acceptance blocks the external destination locally. Owner report Contact starts may increase after queue flush; its contact/view activity ratio may exceed100%. No conversation, payment or sold state should be inferred. Channel distribution remains unavailable.
11. **Professional negotiations:** `http://localhost:3000/dashboard/reuse/analytics?section=negotiations`. In the current default snapshot expect3threads,2accepted agreements and1pending, subject to real subsequent activity. Compare thread count with message/counteroffer count. The resolved denominator excludes pending. Discounts use original asking snapshots; first-response/resolution/accepted-to-reservation/completion distributions show their actual sample sizes. Do not submit a new offer, counteroffer or reservation for this check.
12. **Price benchmark:** Price Intelligence section (`?section=pricing`) → select Dell Latitude5420 → Open price benchmark, or `http://localhost:3000/reuse/2050474c-2857-5167-af6f-8dd2bb0e0cfa/price-benchmark`. Default is exact known specifications. Current asking observations are same-pathway; completed evidence is Professional settled merchandise only. Condition/location/days controls disclose the population. Missing/under5asking or under10completed observations must show an explicit insufficient result, with no invented range. Adequate fixture visuals are labeled isolated; do not manufacture peers to populate production. No automatic price change occurs.
13. **Draft assistance:** select an existing owned draft in Price Intelligence and follow its benchmark link. Existing draft ownership checks apply; public or foreign draft access must not succeed. Do not edit/publish a draft as part of this read-only walkthrough. Proposed-price assistance uses the existing benchmark flow, with no polling added.
14. **Condition/price:** each model's Price Intelligence includes own controlled condition groups only when category/brand/model/non-condition specifications match and each of at least two conditions has five observations. Current sparse data should remain insufficient. There is no invented condition score, default correlation or causal explanation.
15. **Duration:** each model `?section=duration`. Professional currently has one first-completed-sale sample, about1.94days in the recorded snapshot; publication age of active items is separate. Later units do not become duplicate first-sale samples. Community explicitly explains the absent immutable sold timestamp and does not infer it from updated_at. Do not mark an existing Community item sold to fabricate evidence.
16. **Matrix:** each model `?section=performance`. Current sparse listings should remain unclassified until four category peers have at least30detail views and varied ratios. The Professional axis uses retained-save/view activity; Community uses contact/view activity. These are not purchase conversions. Fixture-populated bubbles use actual fixture asking values and are not production evidence.
17. **Geography/category:** each model `?section=geography`. Category bars count current available owned listings. Canonical listing-city cells below5 are suppressed; unknown free-text locations are not guessed. No audience/private-address or shortage inference appears.
18. **Professional money/inventory:** `http://localhost:3000/dashboard/reuse/analytics?section=sales`. Current snapshot:1completed direct order with matching sandbox_confirmed payment,1eligible unit, Rs28,000merchandise,0eligible negotiated completed orders. This existing Sandbox payment record is not live bank settlement; do not initiate a payment. Delivery/HAVEN and confirmed-refund orders are excluded from eligible merchandise. Revenue is not profit. Stock coverage requires quantity>=2, at least3eligible sold units and7observed days; otherwise unavailable. Existing operational inventory and fulfillment reports remain in Professional Reports (`?section=reports`) with their own labeled filters.
19. **Reuse:** each model `?section=reuse`. Professional completed resale is separate from current listings. Community currently shows0owner-reported sold, not verified sales/revenue. Expand Evidence and method on deterministic observations. Existing HAVEN contribution management remains available through My Listings → HAVEN Contributions, without initiating a contribution or lifecycle transition.
20. **Filters:** try7/30/90days, daily/week/month, category/condition/current status, owned listing and canonical listing location. Use a valid custom date range through today; future/reversed/over366day ranges must fail visibly. Refresh/Clear retain consistent interpretation. Collection began24December2026, so earlier visibility is not reconstructed; incomplete periods and unavailable comparisons are explicit. Retained saves are still-existing rows, not lifetime save actions.
21. **Empty/error:** search for a nonexistent title, or choose a genuinely empty supported date/filter selection. Expect empty structure, not a service-error claim. During an actual unavailable API/Python response, expect unavailable/Retry and cleared stale data, not zero activity. Do not alter production data or privileges to test failure; use the isolated runner below.
22. **Responsive/keyboard/persistence:** inspect1920/1440/1024/768/390px. Narrow screens use the Analytics section selector; primary rows fit without horizontal page scrolling. Expand details by keyboard and check labeled teal checkboxes. Refresh the report and repeat after an identified service restart; recorded totals must persist. Keep unrelated services and all business records intact.

## Reproduction commands and evidence

From repository root, run focused Python tests as listed above; `dotnet run --project tests/backend/RelayResale.Tests`; `python tests/backend/relay_resale_readonly.py before`, then `after` around an approved identified restart. Browser runners use the existing approved local accounts/config and Chrome; credentials never print. `relay-resale-live.cjs` checks real pages, `relay-resale-engagement.cjs` performs genuine trusted browsing/contact actions with external contact blocked, `relay-resale-fixtures.py` generates isolated JSON, and `relay-resale-supplement.cjs` intercepts responses only inside its own browser context. No artificial submission endpoint is called.

For production build use the existing isolated verification convention (`CONFLUMIX_VERIFY_BUILD=1`) rather than overwriting the running development output. Final technical readiness, exact counts and occupied-port health are in the completion addendum and sanitized evidence file. All working-tree changes remain uncommitted for the lead; no Git operations are needed to review them.

## Completion addendum — 25 December 2026

Final source and targeted acceptance are complete. Evidence: [sanitized executed checks](evidence/relay-resale-intelligence.json). The final API/Python restart occurred at approximately20:01 Pakistan time; final health inspection at20:03:50 returned200 on all three ports. Two owner dashboards then loaded and refreshed against the restarted services with unchanged KPI text. Browser observations remain prospective QA activity, never historical customer demand.

### A. Existing functionality discovered

Reused the applied shared engagement collector, canonical attribution/deduplication, private persistence, existing RELAY listing/saved/offer/reservation/transaction/payment infrastructure, benchmark engine, Professional Reports, authenticated gateway and shared analytical/chart components. Enhanced the existing benchmark and added one model-aware read-only snapshot/analysis adapter; did not create a second collector, negotiation workflow or lifecycle engine.

### B. Professional Audience & Engagement

Shop Manager → RELAY Seller Center → Seller Analytics → Audience & Engagement, `/dashboard/reuse/analytics?section=audience`. Qualified impressions, clicks, detail views, identifiable viewers, linked CTR, retained/current saves and contact activity; metric-specific trends, complete-day rolling averages, previous coverage, event-specific sources, hour/day heatmap, independent activity comparison and compact owned-listing drill-down. Date/frequency/category/condition/status/region/listing filters use authorized persisted records. See walkthrough steps1,3,4,7–10,20–22.

### C. Community Listing Engagement

Account → My Listings → Listing Engagement, `/account/reuse/listings/analytics?section=audience`; each listing also has View Performance. Direct ownership alone authorizes this report. Shared visibility/save measures plus contact/view activity and owner-reported sold snapshot; no Professional negotiations, commercial reservations, checkout, verified commercial revenue or confirmed sale representation. Trusted WhatsApp-button acceptance intercepted the destination locally: no external message or conversation was created. See steps2,5–10.

### D. Resale intelligence features

Exact-compatible asking-price range and percentile markers; valid unusual observations retained; controlled categorical condition groups; Professional thread outcomes, original-ask discounts, first response/resolution/reservation/completion durations and direct/negotiated separation; first-completed-sale duration versus current listing age; thresholded performance matrix; canonical listing-city suppression; current category supply; eligible merchandise/Pareto and descriptive multi-unit stock coverage; deterministic evidence-backed reuse observations. Existing Professional operational reports remain available. Missing Community sold chronology and sparse groups stay unavailable.

### E. Data Science concepts

The Python adapter `services/analytics/src/reuse_resale.py` uses shared descriptive/temporal/frequency/ratio/funnel/correlation functions and grouping dictionaries/Counters. The existing benchmark module computes median, quartiles, percentiles and population deviation, flags IQR unusual values without deleting them, and checks controlled cohorts. Pearson correlation requires20 varied pairs; matrix requires4 eligible category peers with30views and varied ratios; city suppression minimum5. Meaningful isolated Pandas/NumPy tests and Matplotlib/Seaborn demonstration are retained. Source, denominator, period, threshold and limitations are mapped in [the methods document](../data-science/RELAY_RESALE_INTELLIGENCE.md). No predictive model or condition ordinal score.

### F. Changed files

The working-tree inventory below is the final implementation/test/documentation scope; no database migration or package/dependency change. Ignored local credentials, fixtures, logs, build outputs and screenshots are excluded.

- `apps/api/ReuseBenchmarkEndpoints.cs`
- `apps/api/ReuseListingEndpoints.cs`
- `apps/web/next-env.d.ts`
- `apps/web/src/components/reuse/manage-reuse-listings.tsx`
- `apps/web/src/components/reuse/reuse-detail-page.tsx`
- `apps/web/src/components/reuse/reuse-price-benchmark-page.tsx`
- `apps/web/src/components/reuse/reuse-seller-analytics.tsx`
- `apps/web/src/services/reuse-benchmark.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/data-science/MARKETPLACE_INTELLIGENCE_INTEGRATION_CONTRACTS.md`
- `docs/data-science/STATISTICAL_METHODOLOGY.md`
- `docs/database/BE_RUS_08_VERIFICATION.md`
- `docs/database/BE_RUS_09_VERIFICATION.md`
- `docs/database/BE_RUS_10_VERIFICATION.md`
- `docs/dsa/IMPLEMENTATION_CHECKLIST.md`
- `docs/frontend-flow.md`
- `docs/structure.md`
- `docs/testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md`
- `services/analytics/src/main.py`
- `services/analytics/src/reuse_benchmark.py`
- `services/analytics/tests/test_reuse_benchmark.py`
- `workflow.md`
- `apps/api/ReuseResaleIntelligenceEndpoints.cs`
- `apps/web/src/app/account/reuse/listings/analytics/page.tsx`
- `apps/web/src/components/reuse/reuse-resale-intelligence.css`
- `apps/web/src/components/reuse/reuse-resale-intelligence.tsx`
- `apps/web/src/services/reuse-resale-intelligence.ts`
- `docs/data-science/RELAY_RESALE_INTELLIGENCE.md`
- `docs/testing/RELAY_RESALE_INTELLIGENCE_VERIFICATION.md`
- `docs/testing/evidence/relay-resale-intelligence.json`
- `services/analytics/scripts/demo_relay_resale.py`
- `services/analytics/src/reuse_resale.py`
- `services/analytics/tests/test_reuse_resale.py`
- `tests/backend/RelayResale.Tests/Program.cs`
- `tests/backend/RelayResale.Tests/RelayResale.Tests.csproj`
- `tests/backend/relay_resale_readonly.py`
- `tests/frontend/relay-resale-browser.cjs`
- `tests/frontend/relay-resale-diagnostic.cjs`
- `tests/frontend/relay-resale-engagement.cjs`
- `tests/frontend/relay-resale-fixtures.py`
- `tests/frontend/relay-resale-live.cjs`
- `tests/frontend/relay-resale-supplement.cjs`

### G. Verification results

| Final check | Result |
| --- | --- |
| Focused Python numerical/regression |41passed |
| C# filter/specification policy |19passed |
| Actual authenticated five-width browser |94passed, both models and every new section |
| Isolated populated/empty/error UI |24passed; browser-local fixtures only |
| Genuine browser engagement |33distinct passing assertions across Professional and completed isolated Community paths |
| Real-account HTTP before restart |48passed |
| Real-account HTTP after restart |64passed, including16 exact persisted-field comparisons |
| Post-restart real owner-browser refresh |3passed |
| Private Python missing/wrong key |2passed,401 |
| Existing read-only workflow/media regressions |14passed |
| Frontend build / independent typecheck |Passed;121static pages |
| Full lint |0errors,5pre-existing warnings |
| Final API build |0warnings,0errors |
| Final role/identity/record audit |Restricted grants unchanged; owner events0;15listings/4transactions preserved |

The original combined genuine browser attempt completed the Professional path and recorded26passing assertions before a Community anonymous-detail timeout. An intermediate Community contact attempt returned non-204; its exact status was not captured. API logs show four-connection pool exhaustion during overlapping public/detail/owner browser work. Final isolated Community authenticated13and anonymous7checks passed, including204contact receipt and persisted counter growth. These completed paths establish functional acceptance; the failed attempts remain disclosed and are not counted as passing complete runs. The pool cap, timeout, runtime privileges and shared ingestion implementation were not broadened. Three concurrent read requests per model passed before and after restart. This is not a load-capacity certification.

Existing shared isolated event concurrency/invalid-event acceptance was not replayed: its SQL/collector/schema were unchanged. Current live invalid analytical filters, anonymous access, foreign listing/model access and server-to-server authentication were retested. Fresh hosted history inspection remains403-blocked; production/container execution, a second active Professional shop and genuine sufficiently populated cohorts remain unexecuted/unavailable as described above.

### H. Manual testing

Use the exact22-step walkthrough above: LaptopZ owner `ravianzeeshan036@gmail.com`; Community owner `rehan1159ravian@gmail.com`; separate profiles; real Dell/Lenovo public IDs; no password reset, new account, purchase, offer, sold mutation or message. Browse/card/title/detail, owner refresh, fresh anonymous browser and existing Contact on WhatsApp control have explicit expected analytical results and deduplication caveats. The external-contact interception in automation is not a normal production message flow; manual contact verification should stop before sending anything.

### I. Database status

No migration proposed or applied in Prompt03. Existing accepted shared migration20261224172243 and private RELAY tables suffice. Hosted columns, constraints/indexes, default ACLs and Storage policy catalog were inspected through restricted read-only access. Fresh full history could not be read: MCP transport unavailable, existing authorized CLI returned403 missing database_write, runtime cannot use migration-history schema. No access bypass. Final audit: runtime non-superuser/non-bypass/non-createdb/non-createrole; event/collection SELECT+INSERT only; anon/authenticated/service_role/conflumix_app/conflumix_analytics denied table DML.15listings and4transactions remain. No stock, payment/refund, images, accounts, membership or disabled lifecycle state changed.

### J. Limitations and blockers

The four-connection pool can exhaust during heavier overlapping UI traffic; sequential functional acceptance and three concurrent report reads passed. Investigate broader shared request scheduling/pool use separately before claiming production capacity; do not raise the approved cap silently. Only one active Professional shop was available. Community sold chronology/value, reliable cross-visitor purchase/contact attribution, unsave history, contact-channel history and sufficiently populated genuine compatible groups are absent. The existing Rs28,000 completed example is Sandbox-confirmed and is not live money evidence. Deployment/containers/host quotas and manual project-lead sign-off are unverified. None were replaced with fabricated production records or assumed causal claims.

### K. Final readiness verdict

| Area | Verdict |
| --- | --- |
| Professional engagement |Implemented; real owner/visitor and persisted acceptance passed |
| Community engagement |Implemented; owner/anonymous/contact/separation acceptance passed |
| Persistent integration |Verified after API/Python restart and real dashboard refresh |
| Price intelligence |Implemented; numerical/populated-fixture acceptance passed; real cohorts insufficient |
| Negotiation intelligence |Implemented; existing private records/isolated outcomes verified; no new transactions created |
| Statistical accuracy |Focused41Python/19C# checks passed; explicit eligibility/denominators |
| Business model separation |Verified in API, Python and browser |
| UI/UX |Five widths and populated/error states verified within existing RELAY shells |
| Security/privacy |Available cross-account/model/ownership/private-key cases passed; second Professional shop not available |
| Production deployment compatibility |Source/build compatible; deployment/container/host capacity unverified; pool-pressure limitation open |
| Manual acceptance |Ready using the walkthrough; project-lead sign-off pending |
| Prompt04—FORGE |Implementation handover ready; proceed after lead acceptance of Prompt03 and its documented operational limits |
| Lead review/Git commit |Changes ready for lead review; no agent Git write/commit/push/PR/deployment |

Services intentionally remain running: web3000 PID15416; API5000 PID21472; analytics8000 PID7208. Final inspection returned200 for every service; identities/start times are in the sanitized evidence. Only the identified task-owned API/Python listeners were restarted. The web listener and unrelated developer processes were preserved. The task stops here; Prompt04 has not begun.
