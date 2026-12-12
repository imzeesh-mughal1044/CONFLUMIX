# BE-RUS-04 — Public RELAY discovery and asking-price summary

Date: 2026-12-12. Scope: RUS-01 landing, RUS-02 browse, RUS-03 detail and the approved RUS-02 Data Science enhancement. No BE-RUS-05 transaction workflow was added.

## Implemented contract

| Area | Source and behavior |
|---|---|
| Eligibility | `GET /api/reuse/discovery` reads `app.reuse_listing` where status is `active`, with active RELAY seller participation and store. Draft, removed, expired, reserved and sold records are excluded. Availability remains an independent displayed/filterable field. |
| Search and sorting | Parameterized PostgreSQL query searches title, description, category, seller, locality, brand, model and stored attribute values. Condition, classification, seller type, locality, availability, negotiability, brand/model, category, price range and selected typed category attribute combine before deterministic server pagination. Sort allowlist: newest, asking price low/high and recorded reduction. Maximum page size 48. Existing title trigram and status/category/locality/price indexes are reused. |
| Taxonomy and facets | `/api/reuse/discovery/categories` returns the 35 active parent RELAY categories with eligible listing counts. `/api/reuse/discovery/attributes` exposes only values of active public listings for an active reference definition in the selected category; the typed source label and value drive the browse control. Seller private configuration is not returned. |
| Cards and details | Landing collections and browse use the public API. Detail uses the existing public media proxy, ordered media, stored attributes, repair disclosures and asking-price history; public seller verification is taken from persisted participation status. Related listings use active records of the same standard category. |
| Saved listings | Existing private `app.saved_item.reuse_listing_id` and unique owner/listing index back authenticated save, unsave and list endpoints. The shared Saved Items page and header count read the same persisted records. A guest Save action uses the existing sign-in route. No browser-local RELAY save is authoritative. |
| Data Science | The approved Enhancement document's RUS-02 section requires mean and median asking prices near the result count. ASP.NET sends every filtered listing price, before pagination, to internal FastAPI `/v1/reuse/browse-analysis`. Python deduplicates IDs, checks PKR and numeric nonnegative prices, then calculates mean and median with Pandas/NumPy. Zero matches and analytics service failure are distinct. Asking prices are never labeled sales or benchmarks. The source explicitly keeps detailed charts on DS-03. |

No database migration or browser table privilege was required. Private media still flows through the ASP.NET proxy using server-only Supabase credentials. The API does not return private verification documents or confidential seller data.

## Academic traceability

| Area | Concrete evidence |
|---|---|
| Data Structures and Algorithms | C# validates a bounded filter set and fixed sort modes; PostgreSQL applies search, category/attribute predicates, a deterministic rank with listing ID tie-break and page offsets. Multiple page behavior is source verified but the hosted one-listing dataset cannot demonstrate ordering among peers. |
| Data Science | FastAPI/Pandas/NumPy compute full-filtered-result mean/median asking prices, with ID and currency checks. Detailed DS-03 distributions and RUS-09 completed-sale benchmarks are outside this group. |
| Database Systems | Existing private relational listing, category, media, price-history and saved-item tables provide foreign keys and owner/listing uniqueness; current public query reuses indexes. No new schema or grant. |
| Software Engineering | RUS-01/02/03 routes retain existing components and states; explicit API contracts, bounded integration checks and responsive browser checks are recorded above. |
| Computer Networks | Browser calls Next.js and the ASP.NET REST API; the API reads hosted PostgreSQL and calls internal FastAPI. Private images stream through the API proxy. Local service health and error paths were exercised. |
| Security Blueprint | Active listing/store/participation predicates, parameterized SQL, bearer-authenticated owner-scoped saves, private media proxy and server-only credentials. Cross-account runtime test remains unavailable. |

## Executed checks

| Check | Result |
|---|---|
| ASP.NET Core build | Passed, zero warnings and errors. |
| Frontend TypeScript | Passed. |
| Frontend lint | Passed with zero errors and four existing unrelated warnings. |
| Frontend production build | Passed; 80 static pages generated. |
| Python analytics suite | 35 passed; two environment/deprecation warnings. RELAY browse cases cover duplicate IDs, mixed currency, negative/missing prices, empty and single-observation sets, repeated values and decimal rounding. |
| Hosted public API | One eligible published RELAY listing returned. Search, category, condition, locality, brand, negotiability, selected text attribute, empty price range, empty second page and deterministic sort request passed. Category endpoint returned 35 parent categories, one populated. Invalid sort/minimum/page size and unknown key returned 400; a SQL-shaped search returned zero results. |
| Detail and media | Public detail returned five ordered images, one asking-price history row, active status and category. Proxied image returned HTTP 200 with image MIME. Related endpoint returned a genuine empty set. |
| Authenticated save | Approved demo login succeeded without displaying credentials. Anonymous saved-list request returned 401. Existing listing was saved, observed through a fresh list, then removed; any pre-existing save was preserved. No demo listing was changed. |
| Regression and privacy | TROVE discovery did not include the RELAY listing. An unknown RELAY detail and unrelated image ID returned 404. The approved demo account's RELAY management endpoint returned 200. Its genuine owned-listing set was empty, so no draft ID was available for live public-exclusion testing. |
| Responsive browser | Headless Chrome verified genuine content and no document horizontal overflow on landing, browse and detail at 1920, 1440, 1024, 768 and 390 CSS pixels. |

## Limits and dependencies

Only one eligible hosted RELAY listing was present during acceptance. The related section, multi-item sorting, category diversity, and multi-page navigation therefore have contract checks but no live diverse-data demonstration. No owned draft was available to demonstrate a genuine draft's public 404; the active-status SQL predicate was inspected. Cross-account saved-state isolation needs a second independently authenticated account; the API owner predicate uses the server-resolved account ID and anonymous access was verified, but a second-account runtime test was not run. The shared Saved Items page and header count were source reviewed but not authenticated-browser tested. The public detail has no RELAY seller storefront route because the existing `/stores/[storeId]` flow is TROVE scoped. An offer, reservation, checkout, handover, completed transaction, independent condition verification and product benchmark remain later RELAY groups. Existing price summary uses asking prices only. Broad `ILIKE` search over description/attributes has no dedicated expression index; query plans should be reviewed when the hosted catalogue grows.

Final local services: web `localhost:3000` responding, API `localhost:5000` with `/health` and `/health/db` 200, analytics `localhost:8000` with `/health` 200. All three ports remain occupied by CONFLUMIX services for manual acceptance.
