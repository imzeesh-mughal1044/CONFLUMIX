# Security, Authorization and RLS

## BE-DON-01 private extension proposal (2026-12-18)

Applied `20261218054915` adds owner-RLS profile/document extensions and a private server-only organization-document bucket. Existing browser schema denial remains; no browser/analytics grants or unrelated default privilege change. Eight actual restricted-login assertions verified missing actor denial, owner visibility, foreign profile/document denial, immutable-owner permission, completed-field check and duplicate rejection. MCP could not SET ROLE, so tests used the existing real runtime connection instead of broadening permissions. [Evidence](BE_DON_01_VERIFICATION.md).

## 1. Security boundary

```text
Browser ──HTTPS──► ASP.NET Core API ──Npgsql──► PostgreSQL
   │  Supabase JWT        │ validates token        │ least-privilege role
   │                      │ enforces ownership     │ constraints + audit
   └── Supabase Auth (login, session, password reset)
```

The **API is the business-data boundary.** The browser authenticates with
Supabase Auth and sends the access token to the API. The API validates the
token, resolves the internal `app.app_user`, checks ownership/role/state, and
only then reads or writes business tables with a least-privilege database role.

The browser **must not** query `app` or `ref` directly. Supabase's public
`anon`/`authenticated` roles must not have privileges on those schemas.

## 2. Identity resolution

1. Frontend obtains a Supabase session (`@supabase/ssr`, cookie-based) and sends
   `Authorization: Bearer <access_token>` to the API.
2. API validates the JWT signature/issuer/audience/expiry against Supabase JWKS
   (or the project JWT secret for HS256, per the chosen deployment).
3. API reads the immutable `sub` claim and looks up
   `app.app_user.auth_user_id = sub`.
4. API rejects `pending`, `suspended` or `deleted` accounts as appropriate.
5. The resolved `app_user.id` is used for all ownership checks.

Email is **never** used for authorization or as a foreign key. It is a
synchronized display/contact attribute. If Supabase changes the email, the API
updates `app.app_user.email`; no relationship depends on it.

### First-login provisioning

Registration creates a buyer account only. On first authenticated request the
API may upsert `app.app_user` by `auth_user_id` (idempotent), create default
`user_profile`/`user_setting` rows, and leave seller participation absent until
the user intentionally onboards.

## 3. Database roles

Recommended least-privilege roles (Supabase manages `anon`, `authenticated`,
`service_role`):

| Role | Purpose | Privileges |
| --- | --- | --- |
| `conflumix_migrator` | Schema migrations | DDL on `ref`, `app`, `analytics`; owner of objects |
| `conflumix_app` | API runtime | `SELECT/INSERT/UPDATE/DELETE` on `app`; `SELECT` on `ref`; no DDL |
| `conflumix_analytics` | Python service | `SELECT` on `analytics` and on required `app`/`ref` tables; no writes |
| `anon`, `authenticated` | Supabase public | **No privileges** on `ref`/`app` |

The provisioning sketch is commented at the end of `schema.sql` §14. Execute it
manually as the project owner, not as part of the schema migration, and store
passwords in a secret manager.

`app.activity_record` should be append-only for `conflumix_app`: grant
`SELECT, INSERT` and revoke `UPDATE, DELETE`. The same applies to other history
tables if immutability is desired.

## 4. Authorization model

Authorization is **contextual**, derived from data, not from a global "seller"
role:

| Capability | Derived from |
| --- | --- |
| Buyer actions | Authenticated `app_user` |
| TROVE seller actions | Active `seller_participation(mode='trove')` + owning `store` |
| RELAY seller actions | Active `seller_participation(mode='reuse')` + owning `reuse_listing` |
| FORGE owner actions | `task.owner_user_id = current user` |
| FORGE solver actions | `task_assignment.solver_user_id = current user` |
| HAVEN donor actions | `donation_resource.donor_user_id = current user` |
| HAVEN organization actions | Active `organization_member` with an authorized role |
| Admin/moderation | `user_role` → `platform_admin` / `moderator` |

The API must check both **authentication** and **authorization** for every
mutation: ownership, role, current lifecycle state and referenced-record
consistency. Route guards in the frontend are UX only and are not security.

### Example checks the API must perform

- Only the store's seller can edit a product listing.
- Only the task owner can accept a proposal, and only one.
- Only the assigned solver can submit work for that task.
- Only the donor/seller or an authorized organization member can decide a claim.
- Only the reservation holder can complete the handover.
- A user cannot review themselves, or review without a completed interaction.

## 5. Row-Level Security posture

**Recommendation: do not rely on RLS as the primary boundary, and do not enable
it blindly.**

Reasoning:

1. The browser never connects to business tables, so the classic Supabase
   "client → PostgREST → RLS" pattern is not the architecture here.
2. The API connects with a service-level role; RLS policies evaluated for that
   role either do nothing (if the role bypasses RLS) or duplicate API logic in
   SQL, creating two sources of truth.
3. Many rules are cross-row (completed interaction, quantity locks, one-of-many
   selection) and are better expressed in the API transaction than in policies.

### If RLS is adopted later

Use it as **defense in depth**, not as the only control:

- Enable RLS on `app` tables that a per-user database role could access.
- Set `app.current_user_id` per transaction
  (`SET LOCAL app.current_user_id = '<uuid>'`) after token validation.
- Write policies in terms of that setting, e.g.:
  `USING (owner_user_id = current_setting('app.current_user_id')::uuid)`.
- Keep the API checks; do not remove them because RLS exists.
- Test policies with the actual runtime role, not as superuser.

Do **not** enable RLS on `ref` tables (read-only reference data) or on
`analytics` (read-only projections).

## 6. Sensitive data and privacy

| Data | Storage | Access |
| --- | --- | --- |
| Identity documents | Object storage, `private`/`restricted` bucket; metadata in `app.uploaded_asset` | Admin/verification only; never public |
| Profile contact | `app.user_profile`, `app.user_setting` | Scoped by `contact_visibility`; workflow participants only by default |
| Addresses | `app.user_address` | Owner + order fulfillment context only |
| Handover confirmation codes | `*_handover.confirmation_code_hash` | Hash only; never return the stored hash |
| Payment | Simulated state only | No card data is stored |
| Audit | `app.activity_record` | Admin/support read; append-only |

Rules:

- Never place privileged secrets in `NEXT_PUBLIC_*` browser variables.
- Never log tokens, full contact details or document contents.
- Object paths must be unguessable; use signed URLs with short expiry.
- Return only the fields the caller is authorized to see; avoid `SELECT *` in
  API responses.
- Verification is manual/simulated; status never implies legal certification.

## 7. Audit and accountability

- `app.activity_record` is the append-only business journal: actor, action,
  entity, before/after state, reason, correlation id.
- Domain history tables (`*_status_history`, `*_event`, `*_activity`) capture
  lifecycle transitions with actor and timestamp.
- `app.idempotency_key` prevents duplicate side effects on retries.
- Application logs (request ids, errors) stay in the logging platform; they are
  not a substitute for the business audit journal.

Every privileged mutation (moderation decision, verification decision, order
cancellation by admin) should write both the domain record and an
`activity_record` in the same transaction.

## 8. Secrets and configuration

- Database credentials only in the API/analytics runtime secret store.
- Supabase service-role key never in the browser; the API uses its own DB role.
- JWT validation keys fetched from the provider, not hardcoded.
- Rotate credentials; separate environments (dev/staging/prod).
- `.env` files with secrets are never committed.

## 9. Threat considerations

| Threat | Mitigation |
| --- | --- |
| Forged/expired token | Validate signature, issuer, audience, expiry |
| IDOR (guessing ids) | Ownership checks on every read/write; UUIDs are not authorization |
| Privilege escalation | No client-supplied role; roles resolved server-side |
| Double-spend / over-allocation | Row locks + conditional updates + quantity CHECKs |
| Duplicate submissions | Partial unique indexes + idempotency keys |
| Malicious file upload | Metadata only in DB; type/size checks; private buckets; moderation |
| PII leakage | Field-level response shaping; restricted buckets; no `SELECT *` |
| SQL injection | Parameterized queries (Npgsql); no string-built SQL |
| Mass assignment | Explicit DTOs; never bind DB models directly |

## 10. Verification checklist before production

- [ ] API validates JWT and rejects inactive accounts.
- [ ] Every mutation checks ownership/role/state.
- [ ] `anon`/`authenticated` have no `ref`/`app` privileges.
- [ ] `conflumix_app` cannot alter schema or truncate audit tables.
- [ ] Identity documents are in private/restricted buckets with signed URLs.
- [ ] No secrets in browser env or repository.
- [ ] Audit records written for privileged actions.
- [ ] Concurrency tests cover allocation, reservation, selection and checkout.
- [ ] RLS (if enabled) tested with the runtime role, not superuser.


## BE-DON-02 (2026-12-18)

Need owner RLS uses server transaction actor; public SELECT requires current eligible completed organization via a private boolean-only definer predicate with fixed search_path and no browser EXECUTE grant. No browser table/schema access is added. History/document policies follow the same need identity, with private snapshot/metadata HTTP boundaries; receipt/owner IDs have no runtime UPDATE grant. [Security and tests](BE_DON_02_VERIFICATION.md).


2026-12-18 BE-DON-06: opportunity reads require server matching context, exact listing seller actor or the need owner actor; writes require server matching context after API checks. Evaluation state is runtime-readable and worker-writable. Explicit new-table revocation removes inherited broad defaults before SELECT/INSERT/UPDATE grants; no DELETE grant, browser grants or analytics grants. No existing role membership/default ACL, source-table privilege or private Storage policy broadened. Current completion/suspension and actor/version/receipt guards persist. [Verification](BE_DON_06_VERIFICATION.md).


## 2026-12-19 — TROVE-specific HAVEN contribution refinement

TROVE now uses a six-tab contributor workspace with selected-listing physical offers, explicit seller-sponsored participation, own-product sponsored-sale history, scoped financial contributions and trusted payment return routing. The approved hosted migration is `20261219091415_haven_trove_sponsorship_participation`; no real inventory/payment changed during application or rollback tests. Recipient review, shared commercial/payment engines and RELAY/FORGE separation remain. Source, endpoints, academic/security evidence, manual dataset and exact verification are in [the refinement report](TROVE_HAVEN_CONTRIBUTION_REFINEMENT.md). BE-DON-09 receipt/handover remains later.


## 2026-12-19 — RELAY–HAVEN refinement (approved migrations applied)

Professional/community RELAY now have separate listing-specific contributor workspaces, fixed scoped API aliases, condition/ownership consent, history/notification targeting and authorized descriptive analytics. Existing shared commerce/payments and the uncommitted TROVE implementation are preserved. Both separately approved migrations are applied: `20261219145425_haven_relay_sponsorship_participation` and `20261219145940_haven_relay_consent_argument_fix`. Community allocation retains quantity=1; professional/community allocation and sponsorship consent, commercial reservation, simulated funding and exact release passed restricted-runtime rollback tests. The correction qualifies the requested-quantity argument; signatures and permissions are unchanged. No genuine payment, receipt or inventory edit was performed. See [scope, exact SQL, tests and limitations](RELAY_HAVEN_CONTRIBUTION_REFINEMENT.md).


## 2026-12-19 — TROVE / RELAY / HAVEN merge resolution

All 53 conflicted file contents are reconciled with shared-account main changes while preserving completed contributor isolation, consent, allocation, financial, history and analytical contracts. No migration or genuine marketplace record changed; Git staging remains with the lead. [File inventory, verification and acceptance limits](../testing/TROVE_RELAY_HAVEN_MERGE_20261219.md).


## Shared intelligence persistence — 24 December 2026 (applied)

Migration20261224172243 was approved, reviewed against actual hosted history/schema/default privileges/Storage and applied through MCP. New event/collection tables are private, RLS-enabled, explicitly denied to browser/default/service/analytics roles, with only per-object SELECT/INSERT for the existing restricted API login. No global/default privilege, runtime role attribute, existing table or Storage policy change. Effective grants and real runtime insert/denied update/delete/concurrency were verified with rollback-only fixtures. API resolves eligibility/ownership and returns aggregate JSON only; actual two-account isolation, stored identity, owner self-exclusion and invalid-event rejection passed. [Exact proposal](migrations/SHARED_MARKETPLACE_ENGAGEMENT_PENDING.sql), [actual security coverage and remaining gates](../testing/SHARED_MARKETPLACE_INTELLIGENCE_VERIFICATION.md).

## TROVE Prompt02 reader — 25 December 2026

No schema or grant changes. Hosted history still ends with approved 20261224172243 shared engagement. Only existing API SELECT/INSERT grants remain on that event table; browser roles remain denied. New commercial extraction is explicitly read-only, store-scoped, and never returns raw audience keys. [Actual access checks/coverage](../testing/TROVE_COMMERCIAL_INTELLIGENCE_VERIFICATION.md).


## Configuration07 current security inventory — 30 December2026

See [RLS report](../security/CONFIGURATION_07_ROW_LEVEL_SECURITY.md):115app/15ref/27auth/10storage tables; app25RLS/90without, ref7RLS, FORCE0. No effective browser app/ref schema+table or column grants. All167tables plus18application/analytics views classified. Narrow user_setting pilot uses internal actor UUID in parameterized transaction-local context; auth.uid() is not assumed in Npgsql. No hosted RLS/grants/policies/migrations changed. Exact v01 files are proposals outside automatic migrations. PostgreSQL execution blocked by no isolated instance. Original83history entries/twoindexes/fivediscrepancies retained; operational backup deferred.


## Configuration08 preservation — 31 December2026 PKT

No hosted RLS, grants, role expansion, migration/history repair or immediate revocation activation. All83hosted entries/two promotion indexes/five timestamp discrepancies remain. Next default-off BFF uses existing user JWT to ASP.NET only; no privileged key or browser private-table access. Matching diagnostics are bounded read-only; the existing120s predicate is unchanged and no hosted freshness rewrite is performed. Config07SQL proposals remain inactive; Config06operational backup deferred. See ../security/CONFIGURATION_08_HTTPONLY_AND_BFF.md.
