# Marketplace intelligence integration contracts — Prompts 02–05

24 December 2026 · Prompt 01. Reuse this foundation; do not create another event store, chart library, browser identifier, gateway or statistical helper module. Approved hosted migration `20261224172243_shared_marketplace_engagement` is applied. Local collection is enabled after schema/restricted-role verification. Preserve prospective coverage; do not fabricate history to populate charts.

## Event ingestion v1

`GET /api/intelligence/engagement/config` returns enabled, batchSize24, visibilityRatio0.5, visibilityMilliseconds1000 and deduplicationSeconds1800. Default enabled=false. `POST /api/intelligence/engagement/events` accepts <=24 observations /16KiB JSON:

```json
{
  "browserId": "first-party UUID, required only for anonymous requests",
  "events": [{
    "id": "retry-stable UUID",
    "entityType": "product | reuse_listing | task | need | resource",
    "entityId": "authoritative UUID",
    "type": "impression | listing_click | detail_view | contact_initiation",
    "source": "search | category | homepage | related | saved | discovery | direct | other",
    "occurredAt": "UTC ISO-8601 timestamp",
    "impressionId": null
  }]
}
```

This is a field/type illustration, not a valid test submission. Marketplace is derived server-side (product→trove, reuse_listing→relay, task→forge, need/resource→haven); no client marketplace/account/owner/visitor identity fields. Extra properties rejected. Timestamps max5min old/30sec future. Impression source cannot be direct. ImpressionId only for listing_click and validated to same entity/visitor/source/30min chronology. Contact only for public personal RELAY. Other business event types rejected. JWT uses existing signature/issuer/audience/lifetime validation; inactive identities rejected. An invalid supplied bearer cannot become anonymous. Disabled/missing schema returns503; accepted valid batches return204 uniformly even when ineligible/self observations are ignored, avoiding private-entity enumeration. 400 invalid;401 identity;413 body limit;429 throttle. Navigation never waits for collection.

Public visibility is checked again on the backend using published record, active publisher/store/participation and HAVEN public eligibility predicates. Owner visits are excluded with validated internal identity (HAVEN need: active organization owner membership). Signed-out ownership is unknowable; do not claim perfect self-exclusion/bot detection. Client dedup is conservative; database uniqueness is authoritative. [Counting/privacy details](SHARED_MARKETPLACE_INTELLIGENCE.md).

## Sources and conversion semantics

| Entity / mode | Client observations | Reuse authoritative sources / interpretation |
|---|---|---|
| TROVE `product` | impression, listing_click, detail_view | `saved_item` current saves/retained created timestamps; `cart`/`cart_item` valid current cart state; persisted checkout/order/idempotency and `sales_order[_item/_status_history]`, payment/refund records via existing endpoints. Cart snapshot is not lifetime add count. Checkout-created order is not completed purchase; completed/settled/refunded eligibility remains with existing Python order/seller logic. |
| Professional RELAY `reuse_listing` | impression, listing_click, detail_view | Saved-item snapshot; legacy `reuse_engagement_event` cart_add/checkout_start, ordered negotiations/offers, `reuse_reservation` and events, professional order/payment/transaction/handover evidence. Direct purchase and negotiated purchase are separate valid branches. Acceptance/reservation != completed transaction. |
| Community RELAY `reuse_listing` | above + contact_initiation | Server identifies personal listing ownership. Contact means activating WhatsApp/call/email mechanism, not a conversation. Listing sold state/owner report is owner-reported, not a verified commercial transaction. No community purchase/payment funnel invented. |
| FORGE `task` | impression, listing_click, detail_view | `task_proposal`, manual selection/`task_assignment`, work/submission/event history and authoritative task completion. Respect selected-solver/owner scopes. A proposal or payment is not completed work. No AI ranking/selection. |
| HAVEN `need` | impression, listing_click, detail_view | Need-specific contribution/financial intent/sponsorship requests and persisted state/events, approved `donation_allocation`, authorized handover reader and `haven_handover_receipt`. Funding/allocation/dispatch/partial receipt/final completion stay separate. |
| HAVEN `resource` | impression, listing_click, detail_view | Native resource claims via `donation_claim`/events, allocation and participant-confirmed receipts. Physical quantities require compatible resource/unit; do not sum money/items as one flow. |

Save/unsave use existing successful server workflows; no speculative duplicate client save event. Current saved_item rows cannot prove lifetime saves after deletion or historical unsaves. Where that history does not exist, present a current count and explicitly unavailable historical metric. Existing cart/checkout/proposal/claim/completion rows are authoritative sources, not a command to add a second success log. Contribution/sponsorship initiation must be a persisted valid intent, not an unvalidated button click. Unknown/missing linkage returns not_applicable or independent activity totals; do not manufacture a visitor conversion rate. Prompts 02–05 implement detailed domain funnels from their own existing source contracts.

## Frontend reuse

- `services/engagement-tracking.ts`: `engagementAttributes(entityType,id,detailHref,optionalSource)` returns inert card attributes for persisted UUIDs only. `engagementPolicy` centralizes qualification/queue/windows. `qualifyEvent` is for the observer, not business success claims. No component-local counters.
- `components/system/engagement-observer.tsx`: singleton mounted in root layout; observes all marked cards, trusted anchor activations, contact markers and successful detail markers. `<DetailEngagement entityType entityId/>` goes **only inside a successfully loaded public detail branch**. Do not mark loaders, fixtures, owner editors or failed responses. Source overrides are useful for explicit related/saved surfaces.
- Instrumented existing consumers: product/reuse/task cards, shared ListingCard, HAVEN NeedCard/ResourceCard; PublicProductPage, TaskDetailRoute, successful ReuseDetailPage, HavenNeedDetail and HavenResourceDetail; RELAY community contacts. No card markup hierarchy/class redesign.
- `services/marketplace-intelligence.ts`: typed `readEntityIntelligence(type,id,{from,to,frequency},signal)`. API bearer required. Failure throws; callers never substitute zero. Owner endpoint is a reusable source, not a new production dashboard page.
- `IntelligenceControls`, `defaultIntelligenceFilters`, `reportingDates` provide7/30/90/all/custom, grouping and clear/refresh. Compose existing category/listing/location selectors through children. Apply the same filter object to every KPI/chart/insight. Endpoint currently scopes one entity and therefore category/geographic filtering belongs in later authorized multi-entity adapters, not ignored query parameters.
- `useIntelligence(key,stableLoader)` supplies loading/available/unavailable, data/error and refresh. Use a stable callback (useCallback). AbortSignal plus sequence prevents stale overwrites. Clear stale data during requests/errors. Existing correct dashboard hooks need not be replaced.

## Analytical response and Python contract

Owner-only `GET /api/intelligence/entities/{entityType}/{entityId}?from=YYYY-MM-DD&to=YYYY-MM-DD&frequency=daily|weekly|monthly`. Dates inclusive local calendar dates; default 30 days, max 366 days, future end rejected. Ownership resolved from authenticated account, never supplied owner. Unknown/foreign entity returns404. Anonymous401. Disabled schema, source cap or analytical failure503. `Cache-Control: private,no-store`. No raw visitor/event history.

The API sends bounded private JSON to `POST /v1/shared/engagement-analysis` through the **existing named authenticated HTTP client**, never browser→Python. It supplies marketplace/entity scope, timezone-aware start/endExclusive, observedThrough, collectionStartedAt, frequency and <=20,000 typed observations spanning previous/current coverage. API releases DB connection before Python. No database/Supabase/payment credentials supplied. Existing `AnalyticsAccess` protects this route with the existing server-only key in production.

Response (`EntityIntelligence`): status available/zero_activity; scope; period with incomplete/comparisonAvailable/collectionStartedAt/timezone; qualified totals; associatedClicks; ctr `{status,value}`; uniqueIdentifiableViewers plus definition; comparisons `{status,absolute,percentage}`; source groups with cumulative proportions; timeSeries points/168 day-hour cells; structured insights; quality exclusions; conversion unavailable until reliable domain attribution. Do not reinterpret zero denominator, incomplete collection, unavailable transport or unknown unit as0.

Shared Python utilities are in `intelligence_statistics.py`; [formulas/minimums](STATISTICAL_METHODOLOGY.md). `marketplace_intelligence.generate_insights` is the deterministic rule extension point. Every additional rule must expose count/threshold/baseline/scope/period/method and tests. No service replacement or external AI. `geography.regional_distribution` consumes canonical already-resolved province/district/city IDs, explicit location kind, minimum>=5 (audience cells require distinct internal subjectId values); no residual suppression totals/private coordinates. Later adapters resolve ancestry through existing geography relationships. Listing/task/need/organization location never means audience location.

## Chart interfaces

`components/intelligence/intelligence-charts.tsx` uses the installed Recharts. Every component accepts ChartContext `{title,description,unit,status,methodology?,onRetry?}` and accessible observation/methodology table. Supported states: loading, available, zero_activity, missing_observations, insufficient_data, unavailable, not_applicable, invalid_source.

| Component | Source shape / safeguards |
|---|---|
| `TrendChart` | points `{label,count,rollingAverage?,previous?}`, null gaps remain gaps, max366display points. |
| `ActivityHeatmap` | cells `{day:0..6,hour:0..23,count:number|null}`, timezone; missing is distinct from observed0. Exact text counts, focus/title and legend; local internal scrolling only. |
| `CategoryChart` | points `{label,count,cumulativePercentage?,...series}`, optional `{key,label}` stacked series and pareto=true. Caller provides actual denominator/ranking. Max50display categories; disclose/aggregate overflow before rendering. |
| `HierarchyChart` | nodes `{name,value}`. Current flat category tiles; deeper category adapters may supply the documented Recharts hierarchy when needed. No invented hierarchy/weights. |
| `PerformanceMatrix` | points `{label,x,y,size?,segment?}`, named axes and explicit threshold text; <=200 display points. Caller computes segmentation in Python. |
| `Histogram` | labeled count bins computed by Python; no browser statistics or invented zero distribution. |
| `ComparativeRange` | count,min/lower/median/upper/max, optional selected/percentileLow/High. Ordered finite ranges validated, sample size shown; percentile detail in table and optional dashed range, typical box/observed range/selected point rendered. |
| `ConversionStages` | Python-linked cohort_funnel with stage counts/rates/dropoffs, or activity_comparison. Missing linkage never displays rates as conversions. Alternative paths supplied as separate branch components. |
| `FlowChart` | <=40named nodes/100links `{source,target,value}`, topologically ordered increasing node indices, positive finite same-unit quantities and conserved internal nodes; invalid flow refused. Expose units/flow text via table. |
| `InsightCards` | stable structured insight IDs/title/message/suggestion/rule/count/period. Actual metrics/rules remain in Python. |

Large-source cap is separate from visual display caps. Do not silently pass truncated data as full-cohort statistics. Existing marketplace-specific chart integrations remain intact.

## Per-prompt handover and gates

**02 TROVE:** reuse persisted order/return/seller source services, shared statistics, visibility data, ChartContext/filter/insight modules; extend seller insights behind its typed boundary. Preserve price variants, refunds, actual store scope and private media proxy. Do not call draft/sold-out stock sales or use all detail views for CTR.

**03 RELAY:** retain personal/professional distinction, direct/negotiated alternatives and24-hour offer reservation. Reconcile legacy daily authenticated engagement as separate historical coverage; no double counting/backfilled impressions. Reuse price benchmark sample thresholds and actual completed evidence.

**04 FORGE:** consume task impressions/clicks/views, real proposals/selection/work outcomes, established publisher/solver authorization and normalized skills. Extend deterministic descriptive skill/opportunity insight rules; no scoring/automatic solver selection/employment transformation.

**05 HAVEN:** consume distinct need/resource events and real mechanism-specific intent/allocation/receipt sources. Flow quantities must conserve compatible units; partial receipts remain partial, Sandbox money remains money. Regional data must protect beneficiary/organization privacy. Complete combined acceptance only with actual hosted evidence.

Persistence activation: the approved SQL body is applied as [20261224172243](../../supabase/migrations/20261224172243_shared_marketplace_engagement.sql) after actual MCP history/schema/default/Storage review. Only the new private objects grant API SELECT/INSERT; browser/default/service/analytics roles have no table access. No migration replay, role expansion or historical backfill. Local `Intelligence__EngagementEnabled=true` overrides the safe false source default. Actual collection begins `2026-12-24T17:30:52.423Z`. Other environments require their own explicit post-verification activation. Requests time out after 30 seconds, retry at most twice with the same IDs and never block navigation. Genuine Next Link activations are measured even though Next prevents native navigation; modified clicks are excluded. No retention job or business conversion linkage is claimed. Review [executed verification, manual instructions and readiness](../testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md).

Final acceptance gate closed:18genuine browser flows,36database identity/dedup/owner checks,35original-account HTTP checks,28restart checks and9additional genuine HAVEN organization-owner checks passed. Owner coverage now spans all six facets. The original public need belonged to another organization; the existing Khidmat-e-Khalq owner was verified against owned need9960d274-c954-4a43-bb66-84a13ae7378b, with200/private aggregate, real owner visits excluded, refresh unchanged, anonymous401 and foreign404. No account/membership/ownership change or privileged bearer. Prompt02 is ready; do not duplicate the shared infrastructure. Local development UserSecrets retain the approved enable flag and matching analytics key; source defaults remainfalse elsewhere.

## TROVE consumer implemented — Prompt02, 25 December 2026

GET /api/seller/trove/intelligence → authenticated POST /v1/trove/commercial-intelligence reuses shared events and domain snapshots, with strict own-shop filters and bounded read-only source extraction. [Full consumer/data/response contract](TROVE_COMMERCIAL_INTELLIGENCE.md). Shared summary adds optional ctrComparison (percentage_points) and uniqueComparison; existing fields/default temporal behavior are preserved. Python multi-entity consumers can set include_temporal=False to avoid duplicate per-product charts. PerformanceMatrix adds optional onSelect plus labelled tooltip/keyboard actions. Later marketplaces must retain their own lifecycle/attribution rules.

Prompt02 live acceptance correction: future click association resolves an unknown retry/alias impression ID to the existing qualified same-entity/visitor/source/current receipt-window impression, within30minutes. A known mismatched ID cannot fall back across scopes. One click remains linked per impression; later distinct clicks remain unlinked, and retry/window uniqueness remains authoritative. Concurrent link conflict retries INSERT with a null association, never UPDATE. Existing history is unchanged. Ten actual production-SQL restricted rollback checks verify canonical aliasing, idempotence, later clicks and visitor separation.


## Prompt03 RELAY resale intelligence - 25 December 2026

RELAY GET /api/seller/reuse/listings/intelligence and /api/account/reuse/listings/intelligence -> private POST /v1/reuse/resale-intelligence. Accepted query fields: from/to/listingId/category/condition/status/region/frequency; max366 calendar dates. Response: model, shared audience, metric-specific trends/sources, compact owned listing metrics/catalog, retained/current saves, independent activity comparison, model-specific commerce or null, duration, condition/matrix/geography/category aggregates and deterministic insights/definitions. Community rejects commercial payloads. Source caps: listings2000, events/saves20000 each, negotiations/reservations/transactions10000 each, proposals200/thread and20000total. Overflow503, no partial cohort. Full source/eligibility/ownership and benchmark refinements are documented in RELAY_RESALE_INTELLIGENCE.md. Shared collection/CTR semantics and Prompt01 migration remain unchanged.


### Prompt03 final executed acceptance — 25 December 2026

Prompt03 final acceptance: both RELAY model-specific owner contracts passed48 pre-restart and64 post-restart checks, including identity/saves/commercial snapshot equality, strict query validation, ownership isolation and3 concurrent reads/model. Browser refresh after restart passed. Missing/wrong private Python key401. No migration or privileged browser path; four-connection overlap-pressure and unavailable Community sold chronology remain explicit. See ../testing/RELAY_RESALE_INTELLIGENCE_VERIFICATION.md.


## FORGE Skill & Opportunity Intelligence — Prompt04 (25 December 2026)

FORGE v1 GET /api/tasks/analytics/intelligence: role publisher|solver; shared date/frequency plus taskId/category/skill/status/locationId/arrangement and solver-only mySkills. Strict duplicate/unknown/malformed inputs400, unauthenticated401, inactive403, foreign private task404, source/pressure503; private no-store. Server-bounded actor-selected read-only snapshot → existing private-key POST /v1/forge/skill-opportunity-intelligence. Role-specific audience/private-personal versus public opportunity output; raw visitor/applicant/proposal content/foreign money never returned. No shared collector/event/schema change. Source row caps and two-reader gate documented; no runtime pool expansion. [Full scope/source/null/error contracts](FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE.md); [actual checks](../testing/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE_VERIFICATION.md).


## HAVEN intelligence Prompt05 — 26 December 2026

HAVEN adds private/no-store GET `/api/haven/intelligence?role=organization|resource` → protected POST `/v1/haven/resource-social-intelligence`. Strict from/to/frequency/entityId/category/status/locationId/unit/mechanism allowlist, max366inclusive local dates. Actor selected on server; completed active organization owner or direct resource owner. Response includes options/audience/trends/sources, current entities/compatible quantities, current matching/consent/freshness, mechanism-specific contributions/exact minor totals, durations/geography/insights and explicit unavailable fields. Mechanism narrows business activity only; dates do not turn current cumulative quantities into historical snapshots. Caps fail503; two source readers, Retry-After2, SQL released before Python. Shared collection/migration remains unchanged. [Complete contract](../database/HAVEN_INTELLIGENCE_READ_CONTRACT.md), [methods](HAVEN_RESOURCE_AND_SOCIAL_IMPACT_INTELLIGENCE.md).

## Runtime reliability amendment — 26 December 2026

Existing schemas, ownership and numerical contracts are unchanged. Local analytics must use the existing shared service key through the canonical launcher. Legacy TROVE/RELAY readers release database connections before Python; report GET consumers may make at most3bounded transient attempts, never retrying authorization/validation failures or writes. Failures remain unavailable rather than zero. [Implementation/tests/limits](../testing/ANALYTICS_RELIABILITY_20261226.md).

TROVE/RELAY analytical GETs have a separate20/account/minute quota and explicit429 wait guidance, preserving seller command limits. Shared whole-load deadlines cover session/JSON stalls too. Ownership/statistical output contracts are unchanged.


## RELAY analytical GUI consistency — 26 December 2026

RELAY presentation contract is unchanged for data: actual reporting-filter changes request existing owner-scoped intelligence; section-only URL changes reuse the same response. Professional legacy reports retain separate filters/event definitions. Unavailable, insufficient and zero states remain distinct. Optional chart bar caps and grouped controls are enabled for RELAY only. [Actual checks, limits and manual steps](../testing/RELAY_ANALYTICS_GUI_20261226.md).
