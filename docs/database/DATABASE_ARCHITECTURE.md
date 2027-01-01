# CONFLUMIX Database Architecture

> **Configuration12 status clarification,1January2027:** The initial draft/scaffold statements below are historical, not claims that the current application has no backend/database. Current source has persisted marketplace APIs and restricted PostgreSQL integration;83local migration sources,115app tables/25RLS/859validated constraints were verified read-only. Current hosted history count/provenance remains unverified; see MIGRATION_PLAN.md and the final non-functional handover. No schema change in12.

> **Status: REVIEW DRAFT.** This document describes the proposed PostgreSQL
> design in [`schema.sql`](./schema.sql). It is a design and review artifact, not
> evidence of a deployed database. No migration has been executed against
> Supabase or any shared environment. Source code and dated implementation
> notes remain authoritative for what actually exists.

## 1. Purpose and scope

CONFLUMIX is one platform with four marketplace modes — TROVE (new products),
RELAY (pre-owned goods), FORGE (short-term tasks) and HAVEN (donation and social
impact) — plus shared identity, discovery, activity, notifications and
analytics. This database design supports that unified model while preserving the
distinct workflows and lifecycle rules of each mode.

In scope:

- A normalized, server-owned PostgreSQL schema for all four modes and shared
  capabilities.
- Cross-mode item identity so TROVE → RELAY → HAVEN transitions preserve
  provenance.
- Descriptive analytics read models for the separate Python service.
- Constraints that encode the business rules that must not depend on the browser.

Out of scope (deliberately):

- Real payment capture, refunds, shipping or logistics integrations.
- Government, charity or legal certification.
- Object-storage binaries (only metadata is stored).
- Predictive ML/DL, ranking or automatic worker selection.
- Backend application code, API contracts or generated clients.

## 2. Layered architecture

```text
Browser (Next.js)
   │  HTTPS / JSON
   ▼
ASP.NET Core Web API  ← Supabase JWT validation, authorization, business rules
   │  Npgsql, least-privilege DB role
   ▼
PostgreSQL (Supabase-managed)
   ├── auth.*        Supabase Auth (managed; auth.users is the external identity source)
   ├── ref.*         reference / lookup data
   ├── app.*         business data and invariants
   └── analytics.*   read-only views / materialized views
                        ▲
                        │ read-only SQL role
              Python FastAPI analytics service
```

The database is the **last line of defense**, not the only one. The API enforces
authentication, ownership, role, lifecycle and idempotency; the schema enforces
the invariants that can be expressed declaratively (uniqueness, ranges, state
membership, foreign keys, partial uniqueness). Rules that need cross-row or
cross-table reasoning (for example "a review requires a completed interaction",
or "a RELAY listing must use a RELAY category") are enforced by the API and may
later be reinforced with triggers or `SECURITY DEFINER` functions.

The browser **must not** connect directly to `app`/`ref` tables. Supabase is used
for Auth (and potentially storage); all business reads/writes go through the C#
API. See [`SECURITY_AND_RLS.md`](./SECURITY_AND_RLS.md).

## 3. Schemas

| Schema | Owner | Contents | Access |
| --- | --- | --- | --- |
| `auth` | Supabase | `auth.users` and auth internals | API reads identity only via token |
| `ref` | CONFLUMIX | Categories, attributes, skills, localities, roles, controlled vocabularies | API read; migrator write |
| `app` | CONFLUMIX | All business entities, history, audit | API read/write (scoped); analytics read |
| `analytics` | CONFLUMIX | Views and materialized views | Analytics service read-only |

Reference data is separated from business data so that taxonomies and controlled
vocabularies can be versioned, seeded and reviewed independently, and so that
analytics can join stable labels without duplicating them.

## 4. Conventions

| Concern | Convention |
| --- | --- |
| Table names | Singular `snake_case` (`app.product_listing`) |
| Primary keys | `uuid DEFAULT gen_random_uuid()`; composite PK only for junctions |
| Foreign keys | `fk_<table>_<ref>`; history uses `RESTRICT`/`SET NULL` |
| Unique constraints | `uq_<table>_<cols>` |
| Indexes | `idx_<table>_<cols>` |
| Check constraints | `ck_<table>_<rule>` |
| Triggers | `trg_<table>_<purpose>` |
| Money | `numeric(14,2)`; currency `char(3)` default `'PKR'` |
| Quantities | `numeric(12,3)` where fractional units are possible (HAVEN) |
| Timestamps | `timestamptz`, UTC, `DEFAULT now()` |
| Enumerations | `text` + `CHECK` (not native `ENUM`) for migration flexibility |
| Soft state | Status columns rather than physical deletes for business records |
| Audit | Append-only `app.activity_record` plus domain history tables |

### Why text + CHECK instead of PostgreSQL ENUM

Native enums are painful to extend and reorder in migrations and complicate
cross-language mapping. `text + CHECK` gives the same integrity with simpler
evolution. The trade-off is a slightly larger catalog footprint and the need to
migrate the `CHECK` when a new state is approved.

## 5. Identity model

```text
auth.users (Supabase, managed)
   id uuid  ◄──────────────┐
                           │ auth_user_id (unique, nullable, ON DELETE SET NULL)
app.app_user               │
   id uuid (internal PK) ──┘
   email text (synchronized display/contact attribute)
   status: pending | active | suspended | deleted
   CHECK (status <> 'active' OR auth_user_id IS NOT NULL)
```

Key decisions:

- **Internal PK is `app.app_user.id`.** Business tables never reference
  `auth.users` directly. This decouples domain FKs from the auth provider and
  keeps history valid if an auth identity is removed.
- **Email is not identity.** It is a synchronized display/contact attribute with
  a case-insensitive lookup index. No foreign key or uniqueness rule uses email.
- **One active auth identity per app user** via a partial unique index.
- **Deleted/suspended users** are represented by status, not row deletion, so
  history and provenance survive.

Registration creates a buyer only. Seller participation is an intentional,
separate choice (`app.seller_profile` + `app.seller_participation`). A
both-mode seller gets two participation rows; TROVE onboarding precedes RELAY and
RELAY interest is tracked via `reuse_interest_at`.

## 6. Cross-mode item identity

`app.item` is a stable identity that survives mode changes. `app.item_transition`
records each approved transition (TROVE → RELAY, TROVE → HAVEN, RELAY → HAVEN)
with source/target references, actor, reason, sequence and a provenance snapshot.
`FORGE` tasks are **not** items and never participate in this lifecycle.

Mode-specific listings reference the item via nullable `item_id`, so a listing can
exist without a transition history, and transitions never silently mutate the
source record. A partial unique index prevents more than one open/confirmed
outgoing transition per source record, which stops duplicate active destinations.

The database can express the *shape* of a transition but cannot by itself prove
atomicity across source mutation, destination creation and history. The API must
perform the transition in one transaction; the schema documents the contract.

## 7. Mode isolation and shared capabilities

Mode-specific tables live in `app` but reference mode-scoped reference data
(`ref.category.mode IN ('trove','reuse','forge','haven')`). A listing's category
must belong to the correct mode; this is currently an API rule, not a DB
constraint, because a portable cross-table `CHECK` is not possible without a
trigger. This is recorded as an open hardening item.

Shared capabilities reuse single tables with per-mode context:

- `app.saved_item` — product **or** reuse listing (exactly one).
- `app.review` — exactly one mode context FK; eligibility enforced by the API.
- `app.notification` — polymorphic `entity_type`/`entity_id` deep link.
- `app.activity_record` — append-only audit journal for every mode.
- `app.moderation_record` — polymorphic moderation target.

Polymorphic references (`entity_type`/`entity_id`, `target_type`/`target_id`) are
intentional. They cannot be enforced by a normal FK, so the API validates them
and the allowed type values are constrained with `CHECK`.

## 8. State and history

Lifecycle state is explicit per domain and kept **separate** where the business
requires it:

- TROVE orders: order status, payment state, returns and cancellations are
  distinct records.
- RELAY: negotiation (offers) ≠ reservation ≠ purchase/agreement ≠ inspection ≠
  handover ≠ completion.
- FORGE: proposal ≠ assignment ≠ submission/version ≠ revision ≠ completion.
- HAVEN: proposed ≠ approved ≠ matched ≠ allocated ≠ handover ≠ completed.

State values are enumerated in [`STATE_TRANSITIONS.md`](./STATE_TRANSITIONS.md).
History is preserved through dedicated history/event tables
(`*_status_history`, `*_event`, `app.activity_record`) rather than overwriting
rows. `updated_at` is maintained by a shared trigger.

## 9. Analytics separation

The `analytics` schema exposes read models (views and materialized views) that
the Python service consumes. It never writes to `app`. Materialized views are
created `WITH NO DATA` and refreshed off the critical path; unique indexes allow
`REFRESH ... CONCURRENTLY`.

Metrics are descriptive only: supply, completed transactions, proposal
outcomes, need coverage, handover activity and lifecycle transitions. Listing
counts are never labelled as sales, proposals as completed work, or claims as
deliveries. See [`ANALYTICS_DATA_DESIGN.md`](./ANALYTICS_DATA_DESIGN.md).

## 10. Non-goals and explicit limitations

- No real payment, refund, shipping, tax or government integration is modeled as
  if it existed. `payment_state` is limited to `not_collected` and
  `demo_selection_only`.
- Verification is manual/simulated; `verification_status` never implies legal
  certification.
- HAVEN sponsorship and sale-based contribution are conceptual in project
  guidance but undefined in the PRD, so they are not modeled (DB-DEC-025). Do not
  present them as implemented.
- Storage holds metadata only; binaries and identity documents live in
  private/restricted buckets, never in the database.
- Browser-local prototype data and fixtures are **not** migrated as if they were
  authoritative production records.
- RLS is not assumed to be the security boundary; see the security document for
  the reasoning and the recommended posture.

## 11. Companion documents

| Document | Purpose |
| --- | --- |
| [`schema.sql`](./schema.sql) | Executable DDL draft — single source of truth |
| [`ENTITY_INVENTORY.md`](./ENTITY_INVENTORY.md) | Table-by-table inventory and ownership |
| [`TABLE_SPECIFICATION.md`](./TABLE_SPECIFICATION.md) | Column, constraint and index detail |
| [`RELATIONSHIPS.md`](./RELATIONSHIPS.md) | Foreign keys, cardinality, delete behavior |
| [`ERD.md`](./ERD.md) | Mermaid ER diagrams per domain |
| [`INDEXING_AND_PERFORMANCE.md`](./INDEXING_AND_PERFORMANCE.md) | Index rationale and query patterns |
| [`SECURITY_AND_RLS.md`](./SECURITY_AND_RLS.md) | Identity, roles, grants, RLS posture |
| [`STATE_TRANSITIONS.md`](./STATE_TRANSITIONS.md) | Allowed lifecycle transitions |
| [`ANALYTICS_DATA_DESIGN.md`](./ANALYTICS_DATA_DESIGN.md) | Read models and metric definitions |
| [`DATABASE_DECISIONS.md`](./DATABASE_DECISIONS.md) | Decision register and rationale |
| [`MIGRATION_PLAN.md`](./MIGRATION_PLAN.md) | Phased rollout, validation, rollback |


## Configuration07 architecture preservation — 30 December2026

Browser → API modular monolith → restricted Npgsql datasource remains the business-data boundary. New unrouted DatabaseActorTransaction maps verified Auth sub to active internal app_user in one transaction, sets a parameterized local actor, and closes after commit/rollback. It does not replace public/background or existing domain actor paths. Proposed optional marked-route revocation middleware uses the same pool, one fresh private boolean authority call, no runtime direct Auth grant. Live routes remain unmarked; no SQL applied. [RLS](../security/CONFIGURATION_07_ROW_LEVEL_SECURITY.md) / [revocation](../security/CONFIGURATION_07_SESSION_REVOCATION.md). VerifyFull/max4 unchanged; actual SQL pool-reset/latency acceptance blocked on an isolated instance.


## Configuration08 BFF boundary — 31 December2026 PKT

Isolated browser→Next→ASP.NET→restricted PostgreSQL adds no Next database client/pool or marketplace business authority. Server-only per-session supported Supabase SDK and opaque cookies mediate a default-off explicit read cohort; ASP.NET keeps JWT/ownership/lifecycle enforcement and authorized Python payloads. VerifyFull/max4 unchanged. No schema/grant/migration/provider change. Existing HAVENmatching stale stamp is diagnosed without data mutation; exact120s predicate retained with source-only clearer errors. [Configuration08](../security/CONFIGURATION_08_HTTPONLY_AND_BFF.md).


## Configuration08A — 31 December2026 PKT

Configuration08A adds no schema/index/migration/role/history change. Evaluation-local caching stays inside the original REPEATABLE READ/advisory-lock transaction, with bounded fallback queries and unchanged upsert/deactivation/now() semantics. VerifyFull/pool4 remain. Another runtime holds the evaluator lock; no complete optimized PostgreSQL cycle or transaction-output equivalence is claimed.

See [the A–L handover](../testing/CONFIGURATION_08A_HAVEN_MATCHING_STABILIZATION.md).


## Configuration08B — 31 December 2026 PKT

Read-only pg_locks/pg_stat_activity snapshots identify server backend PIDs, transaction starts and Supavisor application_name, not machines. Native API owns observed local5432 TCP clients; pooler server inventory is not a local-pool-size measurement. Direct same-transaction pg_backend_pid correlation is prepared. No migration, DDL, role, hosted setting, lock release or timestamp write occurred; VerifyFull/pool4 unchanged.


### Configuration08B authorized independent-runtime continuation —31 December2026

The lead authorized graceful separation of the concurrently -k group. Web3000
PID23688 and analytics8000 PID19720 now survive API-only restart. A normal
scheduled API12988 cycle directly correlated PostgreSQL backend3981385 and lock
72006001/transaction05:38:08.221295Z; it committed in47.730s with227 commands.
Current API11704 logs one worker, scheduling explicitly paused. Read-only samples
over a full scheduler interval found no matching lock or stamp advance. All
general/DB health checks200 and approved HAVEN identity/ownership reads passed.
VerifyFull/session5432/pool4 retained. No refresh POST has been issued. Previous
orchestration-permission/unloaded-source blockers are superseded; explicit one-POST
approval and genuine isolated PostgreSQL equivalence remain outstanding. Snapshot
age grows beyond120s while paused, as designed; no freshness extension. See
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md for current evidence,
operational side effects and default-scheduler restoration. No acceptance totals
changed, Configuration06 backup still deferred, Configuration09 not started.


### Configuration08B final approved operational execution —31 December2026

Exactly one explicitly approved prepared-runner refresh POST returned200 in
87.979s; API11704/backend3984711 committed,229 measured client commands,
87.460s post-commit snapshot age and32.540s remaining freshness. No retry.
Protected counts, decisions, notification uniqueness and financial/sponsorship/
allocation canonical digests matched before, immediately after and after observation.

Normal scheduling is restored on independent API18936 (one worker/true);
web23688 and analytics19720 retained their identities; final general/DB health200.
The365.939s authenticated observation records all19 samples per endpoint:
matching13x200/6x503, analytics12x200/7x503; six worker cycles committed, recorded
acquisition failures/pool timeouts0. Overall PARTIAL; sustained120s freshness FAIL.
No semantics extension or clean-window resampling. Genuine isolated PostgreSQL
equivalence remains unverified; Configuration06 backup remains deferred.

Unexpected hosted history drift:83 before/immediately after POST,84 after the
window; new20261231060331 shared_account_theme_preference, actor unverified.
This agent performed no migration/DDL/history write; no repair attempted. Treat
environment isolation as PARTIAL and seek lead review. Exact current criteria,
all response samples, durations, metrics, digests and limitations:
docs/testing/CONFIGURATION_08B_HAVEN_EVALUATOR_ACCEPTANCE.md. Previous waiting-
approval/paused-service notes are historical. No Git writes or Configuration09;
96/247 acceptance totals unchanged.
