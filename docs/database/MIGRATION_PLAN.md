# Migration Plan

> **Configuration12 current reconciliation,1January2027:** Historical design/review text below is not the current deployed inventory. Current local/live-main migration sources83; last privileged hosted evidence84, fresh count UNVERIFIED because restricted history access is denied. Theme column exists but original20261231060331SQL/provenance and preference API/UI persistence source are absent. Preserve both promotion indexes and five timestamp mappings; no repair/replay/DDL. Exact owner recovery plan: [final handover](../testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md#configuration12--final-integration-and-release-gates--1-january-2027).

## BE-DON-01 applied migration (2026-12-18)

Lead-approved `20261218054915_haven_organization_profiles` is applied through Supabase MCP. It adds private organization profile/document extensions, creator-composite FK, owner RLS/scoped grants and a private server-only Storage bucket. Canonical SQL is in `supabase/migrations/20261218054915_haven_organization_profiles.sql`; do not replay the historical review candidate. Actual persistence/concurrency/isolation/Storage and controlled analytics verification passed; temporary records/objects were removed. [Evidence](BE_DON_01_VERIFICATION.md). The original baseline planning passages below are historical.

BE-NPM-07 (2026-12-09): no new migration was applied. Discovery reuses the hosted
BE-NPM-03 listing/category/media schema and BE-NPM-06 promotion schema. Hosted
migration history through `20261208203339` was inspected before this decision.

> **Status: REVIEW DRAFT.** Plan for turning [`schema.sql`](./schema.sql) into
> versioned migrations. **Nothing here has been executed.** Do not run this
> against the shared Supabase project until the design is approved and a backup
> exists.

## 1. Preconditions

- Project lead approves the design and the decision register in
  [`DATABASE_DECISIONS.md`](./DATABASE_DECISIONS.md).
- A dedicated Supabase project (or local PostgreSQL 15+) is available for
  validation, separate from any environment with real users.
- Supabase Auth is configured; `auth.users` exists.
- Backup/restore procedure is known before touching any shared database.
- Migrations run as `conflumix_migrator`, never as the API role.

## 2. Environment strategy

| Environment | Purpose | Data |
| --- | --- | --- |
| Local PostgreSQL 15+ | Syntax/logic validation, tests | Synthetic only |
| Supabase staging | Integration with Auth, API, storage | Synthetic only |
| Supabase production | Real use | Real; migrations reviewed |

Never seed fabricated business transactions into production. Reference data
(categories, skills, reasons, notification types, localities) is legitimate to
seed.

## 3. Local validation (plain PostgreSQL)

Supabase provides `auth.users`; a plain instance does not. For an isolated
syntax check, create a minimal stub **only in the local review database**:

```sql
-- LOCAL REVIEW ONLY — never in Supabase.
CREATE SCHEMA IF NOT EXISTS auth;
CREATE TABLE IF NOT EXISTS auth.users (
    id uuid PRIMARY KEY
);
```

Then apply `schema.sql` (it already creates `pgcrypto`, `pg_trgm`, `ref`, `app`,
`analytics` and the FKs). If the stub is undesirable, run the file with the
single `app.app_user.auth_user_id` FK commented out in the isolated review only.

Validation steps:

```bash
# 1. Create a throwaway database
createdb conflumix_review

# 2. Apply the stub + schema
psql -v ON_ERROR_STOP=1 -d conflumix_review -f /tmp/auth_stub.sql
psql -v ON_ERROR_STOP=1 -d conflumix_review -f docs/database/schema.sql

# 3. Confirm objects
psql -d conflumix_review -c "\dt ref.*"
psql -d conflumix_review -c "\dt app.*"
psql -d conflumix_review -c "\dv analytics.*"
psql -d conflumix_review -c "\dm analytics.*"

# 4. Confirm the transaction committed (no errors above)
```

Expected: the `BEGIN … COMMIT` block applies cleanly; materialized views exist
but are unpopulated (`WITH NO DATA`). Drop the review database afterward.

## 4. Proposed migration sequence

Split the draft into ordered, reviewable migrations. Each migration is
idempotent where practical and has a stated rollback.

| # | Migration | Contents | Rollback |
| --- | --- | --- | --- |
| 0001 | `extensions_and_schemas` | `pgcrypto`, `pg_trgm`, `ref`, `app`, `analytics` | Drop schemas (only if empty) |
| 0002 | `ref_tables` | All `ref` tables and constraints | Drop `ref` |
| 0003 | `identity_and_account` | `app_user`, profile, setting, address, role, status history, notification, preferences, asset | Drop in reverse FK order |
| 0004 | `seller_and_stores` | `seller_profile`, `seller_participation`, `store`, `shop_section` | Drop |
| 0005 | `organizations` | `organization`, `organization_member` | Drop |
| 0006 | `verification` | `verification_request`, `verification_document`, deferred org FK | Drop |
| 0007 | `cross_mode_item` | `item`, `item_transition` | Drop |
| 0008 | `trove_core` | `product_listing`, media, variant, promotion, scope, cart, cart_item | Drop |
| 0009 | `trove_orders` | `sales_order`, items, status history, cancellation, return | Drop |
| 0010 | `trove_bulk` | `bulk_operation`, `bulk_operation_item`, `purchase_requirement` | Drop |
| 0011 | `relay_core` | `reuse_listing`, media, repair, price history | Drop |
| 0012 | `relay_workflow` | negotiation, offer, reservation, transaction, inspection, handover, events | Drop |
| 0013 | `forge` | task, skill, proposal, assignment, submission, revision, activity, completion | Drop |
| 0014 | `haven` | resource, media, need, claim, events, allocation, match, handover, impact | Drop |
| 0015 | `shared` | saved_item, review, activity_record, moderation_record, idempotency_key | Drop |
| 0016 | `updated_at_triggers` | function + triggers | Drop triggers/function |
| 0017 | `reference_seed` | roles, return reasons, notification types, localities, categories, skills | Delete seeded rows |
| 0018 | `analytics_views` | views | Drop views |
| 0019 | `analytics_matviews` | materialized views + unique indexes | Drop matviews |
| 0020 | `roles_and_grants` | **Excluded from the versioned package**: owner-run provisioning template at `supabase/roles_and_grants.owner-only.sql` | Revoke/drop roles |

Notes:

- `0006` adds the deferred `verification_request.organization_id` FK after
  `app.organization` exists; keep that ordering.
- The `updated_at` trigger block must run after all tables exist.
- The full authoritative TROVE (23) and RELAY (35) taxonomies should be seeded
  from the frontend taxonomy sources in a dedicated reference-data migration,
  not fabricated in the core schema.
- `0020` is not committed as a migration. The owner-only SQL template contains
  no passwords or service-role keys; credentials are provisioned through the
  provider/secret manager. This avoids recording a migration that the API role
  cannot execute and avoids exposing business tables through public Data API
  grants.
- The Supabase migration role/project owner applies versioned DDL.
  `conflumix_migrator` is an owner-provisioned DDL role for future owner-managed
  objects; it needs schema DDL rights and role-scoped default privileges before
  objects are created under it.

## 5. Reference data seeding

| Data | Source | Notes |
| --- | --- | --- |
| Roles | `schema.sql` §12 | Global roles only |
| Return reasons | §12 | Controlled vocabulary |
| Notification types | §12 | Event codes |
| Localities | §12 | Representative; extend from product data |
| Categories (TROVE/RELAY) | Frontend taxonomy sources | Full sets in a dedicated migration |
| Categories (FORGE/HAVEN) | §12 roots | Extend as approved |
| Skills | §12 | Descriptive vocabulary |
| Checklist templates | Product/RELAY requirements | Seed when defined |

Base vocabulary seeds use `ON CONFLICT ... DO NOTHING` and stable `slug`/`code`
keys so they are re-runnable. Source-derived taxonomy rows intentionally use
`ON CONFLICT (mode, slug) DO UPDATE` so re-running the generator restores names,
hierarchy, sort order and attribute definitions from the authoritative frontend
sources. Seeds never delete rows or fabricate business transactions.

## 6. Verification checklist after migration

- [ ] All schemas, tables, views and materialized views exist.
- [ ] All FKs resolve; no deferred FK left unadded.
- [ ] `updated_at` triggers attached to every table that has the column.
- [ ] Reference seeds present and idempotent on re-run.
- [ ] Partial unique indexes exist (query `pg_indexes`).
- [ ] `EXPLAIN` on discovery and queue queries uses expected indexes.
- [ ] `anon`/`authenticated` have no `ref`/`app` privileges.
- [ ] API role can CRUD `app`, read `ref`, cannot DDL.
- [ ] Analytics role can read `analytics`, cannot write.
- [ ] Materialized views refresh `CONCURRENTLY` without error.
- [ ] Backup/restore verified in staging.

## 7. Rollback strategy

- Prefer **forward-fix** migrations over destructive rollback in production.
- Each migration documents its inverse; use transactions per migration where
  PostgreSQL allows (DDL is transactional in PostgreSQL).
- Never drop a schema/table with data without an explicit, approved plan and a
  verified backup.
- Materialized views and views can be dropped and recreated safely.
- Role/privilege changes are reversible with `REVOKE`/`DROP ROLE`, but confirm
  no active sessions depend on them.

## 8. Cutover to the API (phased)

1. Apply schema + reference seeds to staging.
2. Implement JWT validation and `app_user` resolution; test with real tokens.
3. Implement one vertical slice (recommended: TROVE listing create/edit/read)
   behind the existing typed service boundary.
4. Add server authorization and constraint-error mapping (`409`/`422`).
5. Add tests for ownership, state transitions and concurrency.
6. Repeat mode-by-mode (RELAY negotiation/reservation, FORGE selection/submission,
   HAVEN claim/allocation/handover).
7. Replace browser-local persistence incrementally; keep the frontend working.
8. Add analytics views consumption after record/metric contracts are agreed.

Do not attempt a big-bang replacement of all browser services.

## 9. Risks and mitigations

| Risk | Mitigation |
| --- | --- |
| Draft has a syntax/ordering error | Validate on local PostgreSQL first |
| Missing `auth.users` in local run | Use the local stub; never in Supabase |
| Category mode mismatch | API validation; consider a trigger later |
| Cross-table rules unenforced | API transaction + tests; targeted triggers if needed |
| Section reordering hits unique constraint | Reorder in one transaction; consider deferrable unique |
| Materialized views stale | Show freshness; scheduled refresh |
| Over-granting privileges | Apply least-privilege roles; verify with the checklist |
| Destructive rollback | Forward-fix; backups; approval |

## 10. Out of scope for this plan

- Executing migrations against the shared Supabase project.
- Writing the C# API or Python analytics service.
- Data migration from browser-local prototype state.
- Production deployment, CI pipelines or secret provisioning.

## Hosted BE-NPM-06 continuation (2026-12-09)

The historical cutover plan above predates the live implementation. The approved promotion migrations are applied to `ddjwwkhvtcmuwkjjukbk`: `20261208203250_be_npm_06_promotions.sql` and grant correction `20261208203339_be_npm_06_event_privilege_fix.sql`. Both filenames match hosted history. See [BE-NPM-06 promotion persistence](BE_NPM_06_PROMOTIONS.md) for constraints, pricing and verified grants. No unrelated migration was applied for this group.

## Hosted BE-NPM-08 purchase migration (2026-12-09)

`20261209143919_be_npm_08_checkout_payments.sql` was applied through Supabase
MCP to project `ddjwwkhvtcmuwkjjukbk`. It extends `app.sales_order` with
checkout idempotency, payment method and immutable buyer/store snapshots, and
adds private `app.payment`, `app.payment_attempt` and
`app.payment_provider_event` tables. Current payment scope is TROVE only;
other modes require approved eligibility and a later migration. A post-apply
check found `anon` without `app` schema usage, no `anon` or `authenticated`
SELECT on `app.payment`, and INSERT allowed for `conflumix_api_login`.
No smoke-test rows were inserted. Local migration filename matches hosted
history. The legacy plan's out-of-scope section predates this approved work.

## 2026-12-10 BE-NPM-08 refinement migration
`20261210180000_be_npm_08_fulfillment_notifications.sql` was applied to hosted project `ddjwwkhvtcmuwkjjukbk`. It is additive: existing notifications and addresses gain fields, orders gain delivery snapshots, and private store shipping and shipment tables are created. Hosted postflight confirmed table existence and API-role access while `authenticated` browser role has no SELECT on these tables. See [implementation contract](BE_NPM_08_REFINEMENT.md).

## Hosted BE-NPM-09 post-purchase migrations (2026-12-11)
Four additive migrations extend the existing shared review, return and notification schema. The local filenames are `20261210204228_be_npm_09_post_purchase.sql`, `20261210204258_be_npm_09_notification_type.sql`, `20261210205503_be_npm_09_review_lifecycle_fix.sql`, and `20261210205731_be_npm_09_order_item_integrity.sql`. They match the four hosted versions assigned by Supabase MCP. Do not reapply these changes. Constraints, grants and postflight evidence: [BE_NPM_09_VERIFICATION.md](BE_NPM_09_VERIFICATION.md).


## BE-DON-02 applied (2026-12-18)

Lead authorized routine additive Group 2 migrations. Supabase MCP applied `20261218080814_haven_need_publication_management` and `20261218082939_haven_need_public_eligibility` once; canonical SQL matches hosted versions. Existing Group 1 migration and marketplace/verification/payment rows are preserved. No reset/redeployment. [Impact and evidence](BE_DON_02_VERIFICATION.md).


## Applied 2026-12-18 — BE-DON-06

`20261218105503_haven_marketplace_requirements_matching`, `20261218105846_haven_native_matching_lifecycle` and `20261218110230_haven_matching_evaluation_state` are applied and mirrored by reviewed SQL. They add nullable independent requirements, guarded private listing opportunities, native match activity and evaluation freshness. Do not reapply. Group 1 `20261218054915` and Group 2 `20261218080814`/`20261218082939` remain unchanged. [Evidence](BE_DON_06_VERIFICATION.md).


## Pending shared address archive (2026-12-18)

Candidate: `docs/database/migrations/SHARED_ACCOUNT_ADDRESS_ARCHIVE_PENDING.sql`. Adds nullable `app.user_address.archived_at` and prevents archived defaults, using existing UPDATE privileges without DELETE/table/Storage grants. It preserves historical order snapshots and requires fresh hosted history/constraints/default-ACL/Storage inspection via Supabase MCP. **The lead explicitly instructed not to apply this migration. It is not an applied migration and must not be replayed as one.** Existing address reads/creation/edit/defaults work without it; removal returns an explicit dependency response. [Verification](SHARED_ACCOUNT_VERIFICATION.md).

## Analytical runtime correction — 26 December 2026

No migration is needed or applied for the analytical availability correction. Existing authorized extraction now releases legacy TROVE/RELAY SQL leases before Python HTTP; schema, indexes, grants, ownership predicates, session5432/TLS/reset and pool4 remain unchanged. [Runtime evidence and remaining hosted connectivity limitations](../testing/ANALYTICS_RELIABILITY_20261226.md).


## RELAY analytical GUI consistency — 26 December 2026

The RELAY analytics GUI correction requires no SQL migration, new query, index, grant or Storage policy. Persisted shop descriptions and analytical observations remain unchanged; browser acceptance submits no business writes. [Actual checks, limits and manual steps](../testing/RELAY_ANALYTICS_GUI_20261226.md).


## Configuration 03 standalone DDL procedure pending - 30 December 2026

No schema/history change was made. The current MCP maintenance identity is available, but no approved standalone concurrent-DDL plus history-only repair/replay procedure exists in the inspected project. Per Configuration03 section6 execution stops before DROP. [The concrete proposal](CONFIGURATION_03_INDEXING_HANDOVER.md) requires dedicated autocommit maintenance execution, successful postflight, then exactly one verified version recorded with approved CLI history repair without replay. No pending version/file was introduced;83 hosted history rows remain unchanged. Do not feed concurrent DROP/CREATE to a transaction wrapper.


## Configuration 03 closed without DDL - 30 December 2026

Configuration04/05 supersedes the earlier execution-procedure gate: index removal is deferred by the lead, selection/evaluation complete. Preserve both indexes/all83migrations. No pending migration file/history repair/client installation was introduced or authorized; no procedure approval is requested to finish this assignment.


## Configuration06 backup/recovery preparation - 30 December 2026

Configuration06 found83hosted/83local SQL migrations but five differing version timestamps. Preserve actual hosted history and local filenames separately; review statement/content equivalence before reconstruction. No repair/replay/rename authorized. See Configuration06 recovery report and full sanitized catalogue; migration reconstruction alone is not data/Auth/Storage restoration.
