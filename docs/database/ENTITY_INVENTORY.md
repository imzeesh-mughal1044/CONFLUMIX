# Entity Inventory

## BE-DON-01 persisted organization extensions (2026-12-18)

`haven_organization_profile` extends existing organization/account/member identity; `haven_organization_document` holds private evidence metadata and server-generated Storage references. These are applied private runtime-owned operations, not browser tables or separate authentication entities. Completion and authenticity remain separate; no payment/review entity was added. [Migration and verification](BE_DON_01_VERIFICATION.md).

> **Status: REVIEW DRAFT.** Inventory of every table, view and materialized view
> defined in [`schema.sql`](./schema.sql). Column-level detail is in
> [`TABLE_SPECIFICATION.md`](./TABLE_SPECIFICATION.md); relationships are in
> [`RELATIONSHIPS.md`](./RELATIONSHIPS.md).

## Summary

| Schema | Tables | Views | Materialized views |
| --- | --- | --- | --- |
| `ref` | 8 | 0 | 0 |
| `app` | 70 | 0 | 0 |
| `analytics` | 0 | 14 | 3 |
| **Total** | **78** | **14** | **3** |

Mutability legend: **Reference** (seeded, slow-changing), **Entity** (normal
CRUD), **History** (append-only/immutable), **Junction** (membership/link),
**Projection** (read model).

## `ref` — reference and lookup data

| Table | Purpose | Mutability | Notes |
| --- | --- | --- | --- |
| `ref.locality` | Shared local-discovery localities | Reference | Slug-unique; optional coordinates |
| `ref.role` | Global platform roles only | Reference | `platform_admin`, `moderator`, `support` |
| `ref.category` | Mode-scoped taxonomy tree | Reference | `mode IN (trove,reuse,forge,haven)`, self-parent |
| `ref.category_attribute_definition` | Typed per-category attribute schema | Reference | Drives listing forms; typed `data_type` |
| `ref.skill` | FORGE skill vocabulary | Reference | Descriptive only, not matching |
| `ref.return_reason` | TROVE return/failure reasons | Reference | Controlled codes |
| `ref.checklist_template_item` | RELAY inspection checklist templates | Reference | Category-scoped, decision support only |
| `ref.notification_type` | Notification event types | Reference | Code is FK target for notifications |

## `app` — shared identity and account

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.app_user` | Internal identity mapped to Supabase Auth | Entity | → `auth.users` (SET NULL) |
| `app.uploaded_asset` | Object-storage metadata only | Entity | owner → `app_user` |
| `app.user_profile` | Public/private profile facts | Entity | 1:1 `app_user`; avatar asset, locality |
| `app.user_setting` | Privacy, locale, notification defaults | Entity | 1:1 `app_user` |
| `app.user_address` | Saved addresses | Entity | → `app_user`; one default |
| `app.user_role` | Global admin role assignment | Junction | `app_user` × `ref.role` |
| `app.user_status_history` | Account status audit | History | → `app_user` |
| `app.notification` | In-app notifications | Entity | recipient → `app_user`; type → `ref` |
| `app.notification_preference` | Per-type channel preference | Junction | `app_user` × `notification_type` |
| `app.verification_request` | Manual/simulated verification workflow | Entity | subject user or organization |
| `app.verification_document` | Documents attached to a request | Junction | request × asset |

## `app` — seller participation and stores

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.seller_profile` | One shared seller identity per user | Entity | 1:1 `app_user` |
| `app.seller_participation` | Per-mode onboarding/verification state | Entity | → `seller_profile`; unique (profile, mode) |
| `app.store` | TROVE/RELAY storefront | Entity | → `seller_profile`; one non-closed per mode |
| `app.shop_section` | Flat TROVE storefront sections | Entity | → `store`; max 30 via check + unique |

## `app` — organizations (HAVEN)

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.organization` | Eligible welfare/community organization | Entity | creator/verifier → `app_user`; locality |
| `app.organization_member` | Authorized organization representatives | Junction | organization × user; one active owner |

## `app` — cross-mode item identity

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.item` | Stable item identity across modes | Entity | owner → `app_user` |
| `app.item_transition` | Cross-mode transition record | History | item, actor; source/target refs |

## `app` — TROVE (new products)

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.product_listing` | New-product listing | Entity | store, seller, item, section, category, locality |
| `app.product_media` | Listing images/video | Entity | listing × asset; one primary |
| `app.listing_variant` | Optional SKU variants | Entity | → `product_listing` |
| `app.promotion` | Store promotion | Entity | → `store`; creator → `app_user` |
| `app.promotion_scope` | Promotion target (product or category) | Junction | promotion × listing/category |
| `app.cart` | Buyer cart (demo) | Entity | buyer → `app_user`; one active |
| `app.cart_item` | Cart line with price snapshot | Entity | cart, listing, variant |
| `app.sales_order` | Demo-checkout order | Entity | buyer, seller, store |
| `app.sales_order_item` | Immutable purchase snapshot | History | order; listing/variant (SET NULL) |
| `app.sales_order_status_history` | Order status audit | History | → `sales_order` |
| `app.order_cancellation` | Cancellation record | History | 1:1 `sales_order` |
| `app.return_request` | Return request and decision | Entity | order, order item, reason |
| `app.bulk_operation` | Bulk operation envelope | Entity | actor, store; preview token |
| `app.bulk_operation_item` | Per-record before/after snapshot | History | → `bulk_operation` |
| `app.purchase_requirement` | Saved buyer requirement set | Entity | buyer, category |

## `app` — RELAY (pre-owned)

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.reuse_listing` | Pre-owned listing | Entity | seller, item, category, locality |
| `app.reuse_media` | Listing images | Entity | listing × asset; one primary |
| `app.reuse_repair_disclosure` | Chronological repair disclosures | History | → `reuse_listing` |
| `app.reuse_price_history` | Asking-price change log | History | → `reuse_listing` |
| `app.reuse_negotiation` | Buyer/seller negotiation thread | Entity | listing, buyer, seller |
| `app.reuse_offer` | Offer/counteroffer sequence | History | → `negotiation`; one pending |
| `app.reuse_reservation` | Auto-expiring reservation | Entity | listing, offer, holder, seller |
| `app.reuse_transaction` | Agreement/purchase record | Entity | listing, reservation, offer, parties |
| `app.reuse_inspection` | In-person inspection | Entity | 1:1 `reuse_transaction` |
| `app.reuse_inspection_item` | Checklist item state | Entity | → `reuse_inspection` |
| `app.reuse_handover` | Physical handover coordination | Entity | 1:1 `reuse_transaction` |
| `app.reuse_handover_event` | Handover status audit | History | → `reuse_handover` |

## `app` — FORGE (tasks and skills)

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.task` | Short-term task/problem | Entity | owner, category, locality |
| `app.task_skill` | Required skills | Junction | task × skill |
| `app.task_proposal` | Solver proposal | Entity | task, solver |
| `app.task_assignment` | Manual selection of exactly one proposal | Entity | task, proposal, owner, solver |
| `app.task_submission` | Versioned deliverable | History | task, assignment, submitter |
| `app.task_revision` | Revision request | History | task, submission, requester |
| `app.task_activity` | Task activity log | History | → `task` |
| `app.task_completion` | Completion outcome | History | 1:1 task, assignment |

## `app` — HAVEN (donations and impact)

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.donation_resource` | Donation resource | Entity | donor, organization, item, category, locality |
| `app.donation_media` | Resource images | Entity | resource × asset; one primary |
| `app.donation_need` | Documented resource need | Entity | requester, organization, category, locality |
| `app.donation_claim` | Receiver claim | Entity | resource, claimant, organization |
| `app.donation_claim_event` | Claim status audit | History | → `claim` |
| `app.donation_allocation` | Quantity allocation to a claim/need | Entity | resource, claim, need |
| `app.donation_match` | Deterministic match suggestion | Entity | need × resource; unique pair |
| `app.donation_handover` | Physical handover | Entity | resource, claim, allocation, parties |
| `app.donation_handover_event` | Handover status audit | History | → `handover` |
| `app.donation_impact_record` | Impact record for a handover | Entity | 1:1 `donation_handover` |
| `app.donation_impact_metric` | Recorded/estimated impact metric | Entity | → `impact_record` |

## `app` — shared cross-domain

| Table | Purpose | Mutability | Key relations |
| --- | --- | --- | --- |
| `app.saved_item` | Saved product or reuse listing | Junction | user × listing; exactly one |
| `app.review` | Shared review with one mode context | Entity | author, subject, context FK |
| `app.activity_record` | Append-only business audit journal | History | actor; polymorphic entity |
| `app.moderation_record` | Moderation case | Entity | reporter/moderator; polymorphic target |
| `app.idempotency_key` | API idempotency cache | Entity | user; unique (user, key) |

## `analytics` — read models

| Object | Type | Purpose |
| --- | --- | --- |
| `analytics.v_trove_listing_supply` | View | TROVE listing supply by category/locality |
| `analytics.v_trove_order_activity` | View | TROVE order lines and totals |
| `analytics.v_trove_return_reasons` | View | Return reasons with labels |
| `analytics.v_reuse_supply` | View | RELAY listing supply |
| `analytics.v_reuse_completed_transactions` | View | Completed RELAY transactions |
| `analytics.v_reuse_offer_conversion` | View | Negotiation/offer aggregates |
| `analytics.v_forge_task_demand` | View | FORGE task demand |
| `analytics.v_forge_skill_demand` | View | Skill frequency across tasks |
| `analytics.v_forge_proposal_outcomes` | View | Proposal → assignment → completion |
| `analytics.v_haven_resource_supply` | View | HAVEN resource supply |
| `analytics.v_haven_need_coverage` | View | Need coverage vs allocations |
| `analytics.v_haven_handover_activity` | View | Handover timing/activity |
| `analytics.v_item_lifecycle` | View | Cross-mode item transitions |
| `analytics.v_platform_activity_daily` | View | Daily activity aggregates |
| `analytics.mv_trove_return_patterns` | Materialized | Monthly return patterns |
| `analytics.mv_reuse_price_benchmark_inputs` | Materialized | Benchmark inputs from completed sales |
| `analytics.mv_haven_impact_summary` | Materialized | Monthly impact summary |

## Entities intentionally absent

- No `dispute` table; disputes are represented by state values
  (`task.status='disputed'`, `task_completion.outcome='disputed'`). A dedicated
  case table is a possible future addition.
- No `payment`/`refund`/`shipment` tables; payments are simulated.
- No `audit_log` separate from `app.activity_record`; application logs stay in
  the logging platform.
- No `session` table; sessions are managed by Supabase Auth.
- No sponsorship / sale-based contribution table. HAVEN sponsorship is described
  conceptually in project guidance but is not defined by PRD functional
  requirements; modeling it now would invent business rules. It is recorded as
  an open decision (DB-DEC-025) with a proposed shape, and is **not** claimed as
  implemented.
- Optional TRD candidates are not modeled: `CompatibilityResult` (on-demand
  computation), `ConditionAssessment` (condition + `attributes` suffice),
  `DataQualityRecord` and `AnalyticalDatasetDefinition` (documented in
  [`ANALYTICS_DATA_DESIGN.md`](./ANALYTICS_DATA_DESIGN.md) instead). Add them
  only if a measured need appears.


## BE-DON-02 (2026-12-18)

Existing `app.donation_need` is the persistent Group 2 entity; `haven_need_event` and `haven_need_document` add audit/private supporting evidence. No duplicate organization, category, payment or contribution entities. [Verified contract](BE_DON_02_VERIFICATION.md).


2026-12-18 BE-DON-06: existing `donation_need.marketplace_requirements` stores separate typed TROVE/RELAY requirements; `haven_listing_opportunity` links an exact need to exactly one real product/reuse listing and seller, preserving potential state/decision/evidence; `haven_matching_state` stores the last successful atomic evaluation. Existing `donation_match` remains native donated-resource compatibility with active/evaluated timestamps. No contribution/payment entity introduced. [Contract](BE_DON_06_VERIFICATION.md).
