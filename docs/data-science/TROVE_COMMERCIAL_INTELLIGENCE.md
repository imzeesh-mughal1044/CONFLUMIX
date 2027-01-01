# TROVE commercial intelligence — Prompt 02

25 December 2026. Read-only seller intelligence using the applied shared engagement foundation. No migration, deployment, price/inventory command, payment, refund, account creation or historical backfill belongs to this implementation.

## Audit and reuse

The inspected branch is `feature/shared-marketplace-intelligence`; Prompt 01 was committed by the lead before this assignment and the starting working tree was clean. Historical scaffold descriptions in early context documents are superseded by current source and the dated shared verification report.

| Existing capability | Decision |
|---|---|
| `TroveSellerInsightsEndpoints`, `seller_insights.py`, `/insights/new-products` | Preserve seller statistics, current inventory, financial reconciliation, review distribution, returns Pareto/heatmap and correlation. Add a link to the new workspace. |
| `TroveAnalyticsEndpoints`, `trove.py`, order/return/promotion analytics | Preserve public catalogue/rating/completeness and existing commercial workflows; do not duplicate their commands. |
| Shared SQL engagement events and collection metadata, browser observer, entity owner summary | Reuse exactly. No TROVE-specific event table or additional browser identifier. |
| Shared statistical helpers, deterministic insight rules, geographic suppression, Recharts/control components | Compose and extend; no new provider, dependency or chart library. |
| Product specifications, active variants, reservations, saved items, cart lines, orders/items/payment/refund records | Read authoritative sources. Snapshot and lifecycle limitations remain explicit. |
| Persistent seller sidebar and product actions | Add Analytics/Audience destinations and one View performance action; preserve the layout and other marketplaces. |

Relevant page/requirement traceability: NPM-01 landing, NPM-02 browse and NPM-03 public detail and prospective observations; NPM-08 seller analytical presentation/DS-02; NPM-09 product management/inventory and NPM-04B category/typed attributes; NPM-13 existing promotion eligibility; NPM-14 order statistics and purchase lifecycle; NPM-15 returns/reconciliation. Existing identifiers are cross-references, not a claim that this group reimplements or completes every feature on those pages. PRD FR-DS collection/cleaning/descriptive-analysis and existing DS-02/DSA/security checkpoints apply. The Data Science enhancement inventory and existing backend handover were consulted alongside the actual sources.

## Architecture and routes

`/dashboard/new-products/analytics` lives inside the existing guarded `SellerWorkspace`. The dedicated audience destination is `/dashboard/new-products/analytics?section=audience`. Section values are `overview`, `audience`, `products`, `sales`, `inventory`, `pricing`, `categories`; `productId` enables an owner-only drill-down. Public product pages contain observations only, never private analytics. The old `/insights/new-products` remains available.

Browser → authenticated `GET /api/seller/trove/intelligence` → existing active TROVE seller/store resolver → parameterized, repeatable-read/read-only SQL → **release connection** → existing authenticated named HTTP client → `POST /v1/trove/commercial-intelligence` → Python/Pandas/NumPy → aggregate-only response → Recharts.

Source: `apps/api/TroveCommercialIntelligenceEndpoints.cs`; `services/analytics/src/trove_commercial.py`; `apps/web/src/services/trove-commercial-intelligence.ts`; `components/seller/trove-commercial-page.tsx` and scoped CSS. Existing Dockerfiles copy these source directories and need no new runtime files or packages. Secrets remain server-only; runtime pooling/TLS/CORS and disabled lifecycle writes are unchanged.

## Contract and counting

Dates are inclusive Asia/Karachi calendar dates, maximum 366 days; API constructs UTC `[start,endExclusive)` and an equal-length previous interval. End dates after today, unordered ranges, duplicate/unknown query keys, unsupported frequencies/statuses and malformed IDs fail 400. Filters: `from`, `to`, `frequency=daily|weekly|monthly`, `productId`, `category`, `status`, `region` (current canonical listing settlement name). Missing dates default to 30 days. UI offers 7/30/90/all/custom. All history starts from observed current product creation metadata and remains subject to the 366-day bound; this is not unlimited archival export.

Published/sold-out filters derive availability from current active-variant/base quantity, matching existing TROVE product management. Every current/previous commercial source is store-scoped; selected current owned products define category/status/settlement/product scope. A supplied unknown/foreign product fails 404 after seller authorization. An account without active TROVE eligibility is rejected by the established resolver. Responses are `private,no-store`. A source/transport failure or bound overflow is unavailable, never zero.

Read caps with overflow sentinels: 2,000 owned products; 20,000 engagement events across both periods; 20,000 retained saves; 50,000 sales lines; 5,000 eligible public comparable products. Collection metadata is mandatory. No silent truncation. Oversized scopes require a separate bounded aggregation design; do not increase privileges or return partial totals. Product responses omit per-product time-series/heatmap copies; the selected aggregate supplies those once. Switching tabs reuses the loaded response. Abort/sequence protection prevents stale requests replacing newer filters. Search/sort/table pagination are presentation-only and do not change KPI scope.

| Metric | Definition / limitation |
|---|---|
| Impressions/clicks/detail views | Existing qualified/deduplicated events; authenticated self visits excluded at ingestion. Counts are observations, not exact humans. |
| CTR | Same-period linked clicks / qualified impressions ×100. Direct views need no prior impression. Comparison uses percentage **points**, not percentage change. |
| Identifiable viewers | Distinct account/browser pseudonyms with detail views in the selected scope. Period unique viewers are deduplicated across products; row uniques cannot be summed. No stitching on sign-in. |
| Retained period saves | Existing saved rows whose `saved_at` is in the selected interval; removed saves are absent. Not a complete successful-save event history. |
| Current saves/cart lines | Current snapshots independent of selected dates. Cart rows are restricted to active carts and are not historical add-to-cart events. |
| Purchase conversion / funnel | Unavailable: no reliable visitor→cart→checkout→completed-order linkage. UI reuses the shared ConversionStages activity_comparison contract, with no sequential conversion/drop-off percentages. |
| Completed orders | Existing completed/return lifecycle cohort with a completion timestamp; period is original placement date, current status. Payment success alone is insufficient. |
| Eligible merchandise revenue | Completed **and** settled PKR orders with matching payment currency/state/amount. Exclude delivery and HAVEN money. Allocate order discount proportionally across all order lines using integer minor units, largest remainder and stable line-ID ties. Product filtering follows allocation so totals reconcile. Entire confirmed-refund orders are conservatively excluded because monetary refund allocation to products is unavailable. Revenue is not profit. |
| Eligible units | Units in eligible orders less physically received return quantities, nonnegative. Confirmed-refund orders are excluded. |
| Average order value | Scoped eligible merchandise revenue / distinct eligible orders. A product filter makes this a scoped merchandise contribution per eligible order. |
| Listing age | Whole days since publication at observation time. Drafts have no age. No stock receipt history exists; never call it physical inventory age. |
| Stock coverage | Current published sellable units / (eligible net units / elapsed observed days). Requires ≥7 days, ≥3 net units and positive available stock. Variants contribute active stock; variant-level coverage is unavailable without sufficient variant history. Reserved stock is already removed by existing inventory workflows and is not subtracted twice. Historical run rate, not forecast. |
| Geography | Current available listing settlement, reused as city-level canonical reference for regional aggregation; ≥5 listings per cell. No customer address/identity, exact coordinates or visitor location is read or inferred. Missing/small groups remain insufficient. |

## Statistical processing and practical use

| Concept and source function | Calculation / minimum | Presentation and purpose |
|---|---|---|
| Collection/cleaning, `analyze_commercial`, shared `analyze_intelligence` | Unique record IDs, source eligibility, bounded timestamps and authoritative ingestion dedup; no fabricated history | Consistent audience/product totals. DB constraints remain authoritative. |
| Frequency/cross-tab, shared `temporal` | Real timestamps in Asia/Karachi; 168 day/hour cells | Metric-selectable trend, activity heatmap and exact count/method tables. Day/hour patterns describe observed attention, not guaranteed sales. |
| Mean/moving average | Seven **full** daily covered bins. Suppress partial initial/final days and weekly/monthly smoothing. | Optional trend overlay; never fill pre-collection days. Previous daily overlay requires complete equal-period coverage. |
| Unique viewers by bin | Distinct subjects per bin; period unique separately | Avoid adding repeated viewers across days/products. |
| Period change, `period_change` | `(current−previous)/previous ×100`; zero baseline/incomplete coverage → unavailable percentage | KPI comparisons; CTR uses absolute percentage-point difference where both rates exist. |
| Median/quartiles/percentiles/variance/stddev/IQR, `benchmark` + shared `describe` | NumPy linear quantiles; population moments; preserve extremes. ≥5 valid peers; IQR unusual-value identification retains shared ≥8 rule. | Comparative asking-price range, selected price marker, peer count, position and optional methodology. No fair/optimal-price claim. |
| Strict price cohorts, `signature` | Other stores only; same TROVE category/currency and exact normalized typed brand, model, unit, package quantity and **full** specification set. No active variants; conservatively exclude stores with active promotions. Missing identity → insufficient. No title guessing or RELAY population mixing. | Helps review pricing only where comparison is defensible. Current single-shop dataset correctly produces insufficient competitive samples. |
| Bivariate median segmentation | Same seller/category; ≥30 views per product, ≥4 eligible products, variation in both axes. Category medians split views vs retained period save/view ratio; equality enters higher group. | Interactive matrix, product tooltip, keyboard drill-down and product table. This alternative activity ratio is explicitly **not purchase conversion**; it need not be a subset probability. Insufficient products remain unclassified. |
| Age distribution | Publication age bins 0–7/8–30/31–60/61–90/>90; no draft replacement date | Listing attention and product drill-down. |
| Revenue Pareto/ABC, `pareto` | Rank eligible product revenue, individual/cumulative shares. ABC ≥3 positive-revenue products. Class entering below80%→A, below95%→B, otherwise C; boundary crossing stays in entering class; equal revenues share first tied product class. Zero revenue separate. | Ranked bars/cumulative line and exact ABC table; no fabricated categories to fill a chart. |
| Category aggregation | Owned current categories; active products, observed impressions/views/retained saves, eligible purchases/units/revenue, views per active product, engagement/revenue share | Ranked comparison/table; observed interest is distinct from purchasing demand. |
| Spatial aggregation | Shared `regional_distribution`, explicit listing-location meaning and minimum5 | Regional bar chart, no paid map or unapproved geometry. |
| Deterministic insights | Shared exposure minimum30; observed peak requires ≥30 events and cell≥5; product visibility≥30/CTR<2%; coverage<7 with run-rate eligibility; revenue concentration≥50% with≥3 revenue products; pricing≥5 peers; available-stock/no-eligible-sales fact | Evidence, thresholds, period and practical review suggestions. No causal claims, auto-pricing/stock changes, ML or external AI. |

Existing public catalogue category mode, price mean/median/distribution and seller financial/review/return statistics remain in their existing modules; not every academic concept needs another graph. `services/analytics/demo/trove_commercial_demo.py` runs the actual functions on **labelled isolated fixtures**, writes ignored component responses and a Matplotlib/Seaborn example, and has no database/network/ingestion access. Test fixtures never enter marketplace history.

## Visual/accessibility decisions

UI/UX Pro Max dashboard/drill-down and accessible statistical-chart guidance was applied within existing deep-teal/Neue Montreal design tokens. Generic generated landing-page, palette and font suggestions were not adopted. Persistent sidebar preserved; scoped CSS; 44px controls, labelled filters, visible focus, semantic tables, keyboard product actions, exact observation/methodology tables, clear units, no raw IDs in visible copy. Table has ten-row pagination and contained horizontal scroll. No new chart dependency. Loading, real zero, insufficient observations and service failure remain distinct.

## Reusable improvements and limits

Shared `analyze_intelligence(..., include_temporal=False)` avoids recalculating duplicate charts for multi-entity adapters while preserving its default behavior. Shared responses add optional unique-viewer comparison and CTR percentage-point comparison. `PerformanceMatrix` adds labelled tooltips and optional keyboard/click drill-down without changing existing consumers' required props. RELAY/FORGE/HAVEN may reuse these; they must define their own business eligibility and attribution.

Single active TROVE shop means no genuine competitive cohort and no live second-active-TROVE-seller session. Configured visitor denial and unknown-product protection are testable; do not claim an unavailable two-active-seller test passed. Source histories for complete saves, cart adds, visitor purchase attribution, physical stock receipt, product costs and audience location remain unavailable, with explicit UI explanations. Production hosting still requires the lead's existing Render/Vercel acceptance and activation; this assignment does not deploy.

Actual checks, transient failures, coverage and manual walkthrough: [verification report](../testing/TROVE_COMMERCIAL_INTELLIGENCE_VERIFICATION.md).

Final prospective-coverage refinement: heatmap day/hour cells with no observed covered time are null/unavailable, not zero; covered bins without events are zero. Live fresh-context tests exposed shared impression-ID aliasing after server deduplication; future ingestion now resolves a canonical same-scope/window qualified impression, preserves later independent clicks, and never edits historical events. Ten actual restricted production-SQL rollback checks pass; see final verification.
