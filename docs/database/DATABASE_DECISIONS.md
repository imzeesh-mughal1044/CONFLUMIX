# Database Decisions

> **Status: REVIEW DRAFT.** Decision register for the proposed schema. Each
> entry records context, decision, consequences and alternatives. "Proposed"
> decisions require project-lead approval before implementation; "Confirmed"
> means derived directly from an approved project rule in `AGENTS.md`,
> `docs/requirements/PRD.md` or `docs/TRD.md`.

| ID | Title | Status |
| --- | --- | --- |
| DB-DEC-001 | Three-schema layout (`ref`, `app`, `analytics`) | Proposed |
| DB-DEC-002 | Internal `app_user` identity mapped to Supabase Auth | Proposed |
| DB-DEC-003 | Email is not identity | Confirmed |
| DB-DEC-004 | UUID primary keys | Proposed |
| DB-DEC-005 | `text + CHECK` instead of native enums | Proposed |
| DB-DEC-006 | `numeric(14,2)` money, `char(3)` currency | Proposed |
| DB-DEC-007 | Mode-scoped single category table | Proposed |
| DB-DEC-008 | Typed category attributes in `jsonb` | Proposed |
| DB-DEC-009 | Cross-mode `item` + `item_transition` | Confirmed |
| DB-DEC-010 | Separate seller participation per mode | Confirmed |
| DB-DEC-011 | Flat TROVE sections max 30 via check + unique | Confirmed |
| DB-DEC-012 | RELAY states kept separate | Confirmed |
| DB-DEC-013 | FORGE manual selection, no ranking | Confirmed |
| DB-DEC-014 | HAVEN states kept separate | Confirmed |
| DB-DEC-015 | No binaries in the database | Confirmed |
| DB-DEC-016 | Payments simulated, no real integration | Confirmed |
| DB-DEC-017 | API is the security boundary; RLS not primary | Proposed |
| DB-DEC-018 | Append-only `activity_record` audit journal | Proposed |
| DB-DEC-019 | Partial unique indexes for state invariants | Proposed |
| DB-DEC-020 | `version` columns for optimistic concurrency | Proposed |
| DB-DEC-021 | Analytics via views + materialized views | Proposed |
| DB-DEC-022 | No multi-seller checkout | Confirmed |
| DB-DEC-023 | Polymorphic references where FKs are impossible | Proposed |
| DB-DEC-024 | No dedicated dispute table (for now) | Proposed |
| DB-DEC-025 | HAVEN sponsorship deferred pending PRD definition | Open |

---

## DB-DEC-001 — Three-schema layout

**Context.** Reference data, business data and analytics have different owners,
lifecycles and access needs.

**Decision.** Use `ref` for controlled vocabularies/taxonomies, `app` for all
business entities, `analytics` for read models.

**Consequences.** Clean grant boundaries; analytics can be read-only; reference
data can be seeded/versioned separately. Slightly more verbose qualified names.

**Alternatives.** Single `public` schema (simpler, weaker separation); separate
database per mode (contradicts one shared ecosystem).

---

## DB-DEC-002 — Internal identity mapped to Supabase Auth

**Context.** Supabase Auth owns credentials/sessions; business history must
survive auth identity changes.

**Decision.** `app.app_user.id` is the internal PK. `auth_user_id` is a unique,
nullable FK to `auth.users(id)` with `ON DELETE SET NULL`. Active accounts must
have an auth identity (`CHECK`).

**Consequences.** Domain FKs never point at `auth.users`; deleting an auth user
does not cascade-delete business history. Requires a provisioning/upsert step.

**Alternatives.** Use `auth.users.id` directly as the business PK (couples all
tables to the provider; risky on deletion).

---

## DB-DEC-003 — Email is not identity

**Status: Confirmed.** Project guidance forbids treating email as identity.

**Decision.** Email is a synchronized display/contact attribute with a
case-insensitive lookup index. No FK or uniqueness rule depends on it.

**Consequences.** Email changes do not break references; duplicates are handled
by the auth provider, not by business keys.

---

## DB-DEC-004 — UUID primary keys

**Decision.** `uuid DEFAULT gen_random_uuid()` for entity PKs; composite PKs for
junctions.

**Consequences.** Non-guessable ids, easy client-side generation, no sequence
coordination. Slightly larger indexes than bigint. UUIDs are **not**
authorization — ownership is always checked.

**Alternatives.** `bigint identity` (smaller, faster, guessable).

---

## DB-DEC-005 — `text + CHECK` instead of native enums

**Decision.** Status/type columns are `text` with `CHECK` constraints.

**Consequences.** Adding a state is a normal migration; no enum ordering issues;
simple cross-language mapping. The `CHECK` must be updated with the API and
docs. Slightly larger catalog.

**Alternatives.** Native `ENUM` (type safety, harder evolution); lookup tables
for every status (over-normalized for small vocabularies).

---

## DB-DEC-006 — Money and currency

**Decision.** `numeric(14,2)` for money, `char(3)` currency default `'PKR'`.

**Consequences.** Exact decimal arithmetic; no floating-point money. Multi-
currency is stored but conversion is out of scope.

---

## DB-DEC-007 — Mode-scoped single category table

**Context.** TROVE, RELAY, FORGE and HAVEN each need categories; they share
structure but not records.

**Decision.** One `ref.category` with `mode IN ('trove','reuse','forge','haven')`
and `UNIQUE (mode, slug)`, self-referencing `parent_id`.

**Consequences.** Shared tooling; no cross-mode category leakage by design. The
API must still ensure a listing uses a category of its own mode (DB cannot
enforce cross-table without a trigger).

**Alternatives.** Four separate tables (duplication); one mode-agnostic tree
(wrong semantics).

---

## DB-DEC-008 — Typed attributes in `jsonb`

**Context.** Category-specific attributes vary widely; a fully normalized EAV
model is heavy for a semester project.

**Decision.** `ref.category_attribute_definition` defines typed attributes;
listings store values in `attributes jsonb` with `jsonb_typeof(...) = 'object'`.

**Consequences.** Flexible forms and deterministic validation in the API.
Trade-off: no per-attribute FK/constraint; validation lives in the API. Index
individual hot attributes later with expression indexes if needed.

**Alternatives.** EAV tables (query complexity); one wide table per category
(migration churn).

---

## DB-DEC-009 — Cross-mode item identity

**Status: Confirmed.** Approved transitions: TROVE→RELAY, TROVE→HAVEN,
RELAY→HAVEN. FORGE is not an item lifecycle.

**Decision.** `app.item` holds stable identity; `app.item_transition` records
each transition with source/target refs, actor, reason, sequence and provenance
snapshot. Listings reference `item_id` (nullable).

**Consequences.** Provenance survives mode changes; source is not silently
mutated; duplicate active destinations are prevented by a partial unique index.
The API must make the transition atomic.

**Alternatives.** Copy records without identity (loses history); mutate the
source listing in place (destroys provenance).

---

## DB-DEC-010 — Separate seller participation per mode

**Status: Confirmed.** Buyer-first registration; intentional seller onboarding;
both-mode means TROVE first, RELAY interest tracked separately.

**Decision.** `seller_profile` (one per user) + `seller_participation` (one row
per mode) with `reuse_interest_at`.

**Consequences.** Onboarding state is explicit per mode; a user can be a TROVE
seller without being a RELAY seller. Business type is optional.

---

## DB-DEC-011 — Flat TROVE sections, max 30

**Status: Confirmed.** Sections are flat, store-scoped, max 30, not nested.

**Decision.** `shop_section.sort_order smallint CHECK 1..30` +
`UNIQUE (store_id, sort_order)`.

**Consequences.** The maximum is enforced without a trigger; ordering is
unambiguous. Reordering must update rows in a transaction (deferrable unique is
a possible refinement).

---

## DB-DEC-012 — RELAY states kept separate

**Status: Confirmed.** Negotiation, agreement, reservation, purchase, inspection
and handover are separate concepts.

**Decision.** Distinct tables and states for negotiation, offer, reservation,
transaction, inspection and handover.

**Consequences.** No state collapse; each step has its own audit and timing.
More tables and API steps, matching the real workflow.

---

## DB-DEC-013 — FORGE manual selection

**Status: Confirmed.** No AI matching/ranking/automatic selection; short-term
tasks, not employment.

**Decision.** `task_proposal` + `task_assignment` with unique constraints; one
manual selection per task.

**Consequences.** No scoring/ranking columns. Selection is an explicit owner
action recorded with actor and time.

---

## DB-DEC-014 — HAVEN states kept separate

**Status: Confirmed.** Proposed, approved, matched, allocated, sponsored and
handed-over/completed are distinct.

**Decision.** Distinct statuses and tables: need status, claim, allocation,
match, handover, impact.

**Consequences.** Approval ≠ fulfilment; matches are suggestions; allocation
decrements available quantity under a lock.

---

## DB-DEC-015 — No binaries in the database

**Status: Confirmed.** No secure object storage exists yet; use metadata only.

**Decision.** `app.uploaded_asset` stores bucket/path/mime/size/visibility;
binaries live in the storage provider. Identity documents use private/restricted
buckets.

**Consequences.** DB stays lean; access control moves to storage policies and
signed URLs. Task submissions use `links[]` (no upload).

---

## DB-DEC-016 — Payments simulated

**Status: Confirmed.** No real payment/refund integration.

**Decision.** `payment_state IN ('not_collected','demo_selection_only')`.

**Consequences.** No card/payment data stored; UI must label payments as demo.
Adding real payments later requires a new design and PCI considerations.

---

## DB-DEC-017 — API is the security boundary

**Decision.** The C# API enforces authn/authz; RLS is optional defense in depth,
not the primary control. Browser has no `ref`/`app` privileges.

**Consequences.** Single source of authorization logic; RLS can be added later
without becoming a second source of truth. Requires disciplined API checks.

**Alternatives.** Supabase-client-direct + RLS (does not fit the C# API
architecture or cross-row rules).

---

## DB-DEC-018 — Append-only audit journal

**Decision.** `app.activity_record` records actor/action/entity/before/after/
reason/correlation; application role gets no `UPDATE`/`DELETE`.

**Consequences.** Accountable history across modes; grows over time (retention/
archival may be needed). Domain history tables complement it.

---

## DB-DEC-019 — Partial unique indexes for state invariants

**Decision.** Use partial unique indexes for: one active reservation per
listing, one open negotiation per pair, one pending offer per negotiation, one
open proposal per solver/task, one pending claim per user/resource, one primary
media, one active cart, one non-closed store per seller/mode.

**Consequences.** Races are stopped at the database. Error handling must map
unique violations to `409 Conflict`.

---

## DB-DEC-020 — Optimistic concurrency `version` columns

**Decision.** `version` on listings, orders, reservations, tasks, proposals,
claims, resources, negotiations where concurrent edits matter.

**Consequences.** `WHERE version = :expected` prevents lost updates; API returns
`409` on mismatch. Quantity-critical operations still use row locks.

---

## DB-DEC-021 — Analytics via views and materialized views

**Decision.** Real-time `analytics.v_*` views; scheduled
`analytics.mv_*` materialized views with unique indexes for concurrent refresh.

**Consequences.** Python service reads stable, documented shapes; heavy
aggregations stay off the request path. Freshness caveats must be shown.

---

## DB-DEC-022 — No multi-seller checkout

**Status: Confirmed.** One order belongs to one store/seller.

**Decision.** `sales_order` has a single `store_id`/`seller_profile_id`.

**Consequences.** Simpler totals/status/returns; a cart spanning stores must be
split into multiple orders by the API (or disallowed).

---

## DB-DEC-023 — Polymorphic references

**Decision.** Use `entity_type`/`entity_id` (and variants) for notifications,
activity, moderation, transitions and bulk items; constrain types with `CHECK`
and validate pairs in the API.

**Consequences.** Avoids many nullable FKs and join tables; loses referential
integrity. Reconcile orphaned references in analytics/data-quality jobs.

---

## DB-DEC-024 — No dedicated dispute table (for now)

**Decision.** Represent disputes with `task.status='disputed'`,
`task_completion.outcome='disputed'`, `reuse_handover.status='issue_reported'`,
`donation_handover.status='issue_reported'`.

**Consequences.** Adequate for the current scope; a dedicated case-management
table is a future addition if disputes need evidence, assignment and resolution
workflow.

---

## DB-DEC-025 — HAVEN sponsorship deferred pending PRD definition

**Status: Open.** Project guidance describes HAVEN conceptual workflow with
"direct/partial/sponsored contribution" and "optional sale-based contribution,"
and requires sponsored to remain distinct from proposed/approved/matched/
allocated/handover/completed. The PRD and TRD do not define sponsorship fields,
rules or states, and the frontend prototype does not implement them.

**Decision (provisional).** Do **not** model sponsorship or sale-based
contribution yet. Do not add a `sponsored` status that would imply a defined
workflow. Record the gap.

**Proposed shape if approved later.** A `donation_sponsorship` table with:
sponsor (user/organization), target (need and/or resource), `source`
(`direct`/`sale_based`/`in_kind`), quantity or monetary amount + currency,
`payment_state` (simulated), status (`pledged`/`confirmed`/`cancelled`), optional
`sales_order_id` for sale-based contributions, and timestamps. It would be
separate from `donation_allocation` and `donation_handover`, and would not by
itself mark a need fulfilled.

**Consequences.** The current schema cannot represent sponsorship; any UI or
report must not claim it. Add the table and a need status/aggregate only after
the project lead defines the rules.

---

## Open decisions (not yet registered)

- Supabase JWT validation method (JWKS vs shared secret) and key rotation.
- Database library/ORM and migration tool (raw SQL vs EF Core migrations).
- Whether to enable RLS and how to set the per-transaction user context.
- Whether to add triggers for cross-table rules (category mode, section/store
  consistency) or keep them API-only.
- Minimum sample threshold for RELAY price benchmarks.
- Retention/archival policy for audit and notifications.
- Currency policy if non-PKR listings are allowed.
