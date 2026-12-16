# BE-TSM-01 category integration — 2026-12-07

## Targeted PDF runtime correction

The process serving localhost:5000 returned 404 for the attachment POST route, despite current source registering that route. Verified executable path belonged to this project's older running API. Restarted from current source. Inspection also confirmed the API user-secrets configuration lacked `Supabase:PublishableKey`; task creation uses PostgreSQL independently, while attachments require this key for Storage. Configured the existing project public key in local .NET user secrets without printing it, and restarted Development API successfully on port 5000. Added a configuration-specific 503 response instead of letting missing configuration produce an opaque upload failure. The example API configuration now includes the required key placeholder.

Task UUID sequencing was already correct: POST/PUT task completes before uploading. Frontend now rejects unsupported/oversized files before saving and gives a specific 404 explanation that the task is already saved and retry reuses its identity. Existing pending-file queue and serverTask ID remain retained on failure. No skill changes or migrations were made in this targeted cycle.

API isolated build passed without warnings/errors. Typecheck remains blocked by unrelated auth/seller errors; no FORGE diagnostics. Anonymous attachment list returns 401 on rebuilt API. Full authenticated PDF upload, download, removal and Edit hydration remain pending; no credentials/test token were available to this test session, and prior browser integration startup failed. Do not describe PDF round-trip persistence as verified until these steps pass. API currently runs with Development configuration at localhost:5000.

## Authorized attachment implementation

Lead authorization relayed in the latest brief explicitly includes the dedicated private bucket and least-privilege policies. Applied `20261207161200_forge_task_attachments`; verified bucket private, 5 MB per object, JPEG/PNG/WebP/PDF allowlist, and owner-folder INSERT/SELECT/DELETE policies. No public access or service key is used. Local filenames for all three FORGE migrations now match hosted versions: 20261207143747 categories, 20261207152307 details, 20261207161200 attachments. Earlier local filenames below describe history only.

`TaskAttachmentEndpoints.cs` exposes GET/POST `/api/tasks/{taskId}/attachments` and GET/DELETE `/api/tasks/{taskId}/attachments/{attachmentId}`. API resolves owner from JWT, scopes task and attachment lookups, generates object paths, checks signatures and size, and stores `app.uploaded_asset` with `app.task_attachment` in a transaction. Caller JWT plus publishable key is forwarded to Storage; privileged credentials are not required. Download is a server-authorized attachment response. Only publisher retrieval is currently supported. Upload/remove are restricted to authoring states. Runtime configuration requires `Supabase:Url` and `Supabase:PublishableKey`.

The form lists persisted attachments, downloads through authenticated API requests, uploads selected files after task save, and removes attachments on confirmation. Progress identifies the current uploading file. Successful uploads are removed from the pending queue so retry does not repeat them. A failed upload preserves the saved task identity for retry. Existing attachment rows are not replaced during ordinary field updates. Database failure after upload attempts object cleanup. Cross-service failure recovery is not fully verified; cleanup failures can require operator reconciliation. Limits (10 files, 5 MB each, supported signatures) are implementation defaults requiring lead acceptance; no numeric limits were located in the inspected blueprint extracts.

DS report `For Agents/CONFLUMIX - Data Science Enhancement .docx`, TROVE/FORGE report section 2, lists 13 enhanced pages. FORGE entries are TSM-02, TSM-07, TSM-08, TSM-09 and DS-04. Neither TSM-04 nor TSM-05 is assigned a graph or analytical enhancement. Normalized task/category/skill relationships are retained for those future analyses.

API isolated-output build passes with zero warnings/errors. Frontend typecheck has existing auth/seller errors and no FORGE diagnostics. Browser startup fails with `codex/sandbox-state-meta: missing field sandboxPolicy`; no authenticated acceptance task was created in this cycle. End-to-end upload/download, edit preservation, second-account rejection and lifecycle tests remain pending. Do not mark BE-TSM-01 complete from this evidence.

Manual acceptance: restart API with the current source and configuration, sign in, create a clearly labelled acceptance task at `/tasks/new`, populate every category answer and compensation condition, select two approved skills, and upload a small valid PNG/PDF. Use the returned UUID in `/tasks/{id}/edit`; verify every value and attachment, change only title, save and refresh, then verify other fields unchanged. Add/remove an attachment and refresh. Inspect task ID/version, category_fields, compensation_conditions, task_skill and task_attachment rows plus private Storage object. Repeat edit/download using a second authorized account and expect rejection. No concrete new task URL is available until this test is run.

## Final-cycle hydration repair

Category-specific answers and compensation conditions were omitted from both create/update payloads and database persistence; edit initialization reset them to empty. Added `category_fields` (object JSONB) and `compensation_conditions` (text), DTO fields, transactional writes, retrieval and form hydration. Older omitted values cannot be reconstructed. Omitted fields in older API clients preserve existing values through COALESCE. Length/count checks bound these inputs. Repeated clicks while the form is busy are ignored.

Migration local source `20261207160000_forge_authoring_details.sql`, applied by MCP as hosted `20261207152307_forge_authoring_details`; verified in migration history. Do not reapply under the local version. Category migration mapping remains documented below.

API build to `tmp/forge-build` passes with zero warnings/errors. Standard output build is blocked by the running API executable lock; the running server must be restarted to use the changes. Typecheck still fails in unrelated auth/seller modules; no FORGE diagnostics. End-to-end authenticated create/edit tests remain pending. Attachments still require a dedicated private bucket and access policy review; standing authorization excludes shared security-policy changes. No attachment upload success or DS completion is claimed.

## Edit navigation correction

Both My Posted Tasks and Task Details sent `task.slug` to `/tasks/{identifier}/edit`, while `/api/tasks/{taskId:guid}/edit` requires the persistent UUID. Both links now send `task.id`. The client uses the successful owner-scoped API response for authoring eligibility rather than comparing mutable display names. Draft, published and receiving_proposals are editable; later lifecycle states remain blocked by the API. Existing UUID/version and owner predicates in PUT remain unchanged.

Read-only hosted verification found task `38933c64-b67e-4219-921e-5443723daa19`, slug `birthday-card`, status published, version 1, category graphic-design, required skill graphic-design, zero proposals and zero assignments. Its owner maps to an Auth identity. This establishes stored creation relationships, not a successful edit test. No statuses were modified through SQL and no migration was needed.

The exact reported phrase `Task is not authoring` was not found in current apps/tests source. Confirmed defects are the slug/UUID mismatch and client eligibility handling; attribution of the exact phrase requires a captured running response. API build passed with zero warnings/errors and whitespace checks passed. Authenticated browser edit/update, refresh and second-account tests remain pending. Existing attachment and DS limitations described above remain unresolved.

## Required skills correction

The form previously accepted arbitrary text and sent names in `skillIds`. The API only resolved existing active vocabulary rows, so unseeded text failed with `One or more skills are unavailable.` Hosted inspection found six active skills: Copywriting, Data Cleaning, Data Entry, Graphic Design, Research, Web Development. No reference-data migration was applied for this fix; additional/custom vocabulary requires specification confirmation.

The existing input now suggests options retrieved from `/api/tasks/skills`, requires a matching option, prevents duplicate names, and submits distinct UUIDs. Edit loading uses the names returned by the persisted task's `Skills` collection and resolves current UUIDs before saving. Unavailable old selections must be removed before resubmission. The backend's active-skill predicate, composite task-skill primary key and transactional association replacement remain intact.

ASP.NET build passed with zero warnings/errors; diff whitespace check passed. Authenticated publication, relationship persistence, two-account isolation and refresh tests remain unexecuted. Existing auth/seller TypeScript errors block a clean full frontend check. The supplied DS document was searched for TSM-04/TSM-05 identifiers without matches; this alone does not establish that no associated enhancement applies. No analytics were added. Normalized `app.task_skill` references remain compatible with future skill-frequency aggregation.

Standing authorization: the project lead's authorization relayed in this session covers non-destructive FORGE/HAVEN migrations. Shared security/auth changes and destructive operations require separate approval. Check local and hosted migration history before each deployment and retain MCP confirmations.

Applied through Supabase MCP: `forge_authoring_categories`, hosted version `20261207143747`. Local source: `supabase/migrations/20261207180000_forge_authoring_categories.sql`. The different version is generated by MCP; do not apply the local source a second time.

Verified hosted parent counts: Software & Development 12; Design & Multimedia 8; Writing, Language & Documents 6; Data & Analytics 6; Marketing & Online Business 5; Administrative & Educational Tasks 3. All 40 children and six parents are active. Existing broad categories and task identifiers are retained. Existing `research` and `data-analysis` rows retain their IDs and become children of their corresponding groups.

The original form submitted `Design`, a display label, while the API accepts UUIDs or slugs. The form now resolves the selected task-type slug from `/api/tasks/categories` and submits the returned UUID. Edit initialization uses the persisted category slug. Unavailable dropdown options are disabled. API validation still requires `mode = 'forge'` and `is_active`.

Verification: ASP.NET build passed without warnings. Frontend typecheck reports existing auth/seller errors; no task-component errors. Authenticated endpoint creation, update, isolation, inactive-category rejection and refresh persistence have not yet been executed. Category reference persistence is verified; task persistence is not claimed by this report.

Acceptance: sign in and open http://localhost:3000/tasks/new, select Graphic Design, provide complete task fields and an approved skill, publish, inspect the POST response ID, then open `/tasks/{id}/edit`. Confirm request categoryId matches the UUID returned for `graphic-design`; inspect `app.task.category_id` through an authorized database session. Repeat edit and refresh; verify the same task ID. Use a second authorized account for ownership rejection tests.


## FORGE category search correction ? 16 December 2026

API-backed search/select now uses existing parent/group metadata, normalized name/group matching and explicit loading/empty/error/retry states. Persisted edit slugs and specialized fields are preserved; Solver search shares the matcher. All 50 active reference records and 40 authored field mappings verified, frontend category/Studio/notification regressions and typecheck/lint pass, and real draft/publish/edit helpers pass rollback-only persistence/owner checks. Existing category UUIDs/skill declarations and DS-04 inputs remain unchanged; no new metric, schema, API contract or migration. Browser/native-popup acceptance remains manual due sandboxPolicy initialization failure. Existing web/API reused on 3000/5000 (healthy); analytics 8000 not running or required. [Implementation, tests, affected files and manual checks](../testing/FORGE_CATEGORY_SEARCH_20261216.md).


### FORGE dependent category selectors ? 16 December 2026

Supersedes the single grouped picker: Category uses six existing parent groups; Task category is disabled until selection and then shows only its children. Search/clear and native scrolling/keyboard behavior retained. Parent changes clear incompatible selection after the existing attribute-protection confirmation; edits restore parent from saved leaf. Solver uses grouped multi-checkboxes and preserves legacy saved selections. Verified inventory: 50 active records = 6 groups + 40 original task categories + 4 standalone legacy records; no taxonomy/database write. Typecheck, targeted lint, expanded category regression and seven FORGE suites pass. Native popup/signed-in visual acceptance remains manual; current web/API healthy on 3000/5000; analytics 8000 stopped. Existing DS-04 UUID declarations/analytics contracts preserved. [Exact inventory, changes, evidence and acceptance](../testing/FORGE_CATEGORY_HIERARCHY_20261216.md).


### Publisher-only custom required skills ? 16 December 2026

Task authoring/editing accepts free-text skills with optional verified-label suggestions, Add/Enter, chips, normalized dedupe and neutral pristine validation. Solver UI/client and complete role rows are unchanged. Approved hosted migrations 20261216070011 (private task_custom_skill + unified invoker view) and 20261216070344 (narrow inherited view writes) are aligned locally. Existing UUID/custom declarations feed read-only normalized coverage and DS-04 extraction without taxonomy/profile writes; Python response/formulas unchanged. Frontend/real-helper persistence/coverage/notification checks and 86 Python tests pass; signed-in browser acceptance remains manual. [Changes, fingerprints, security, exact tests and acceptance](../testing/FORGE_PUBLISHER_SKILLS_20261216.md).


### FORGE skill review and approval deviation ? 16 December 2026

Both applied skill migrations remain unchanged. The additional view-write restriction lacked separate lead approval; current lead disposition is to keep it, with the deviation documented for Zeeshan. Solver role/reference hashes and all 50 category inventory records match baseline. Primary custom persistence/coverage and SQL-to-Python demand checks plus cumulative FORGE/86 Python tests pass. Legacy analytics.v_forge_skill_demand has no discovered runtime code or hosted view/function consumers, excludes custom requirements and includes drafts; no correction migration prepared. Active primary demand includes custom keys, but secondary heatmap/discovery group raw case-sensitive labels, so cross-surface normalization remains PARTIAL. Shared /insights is also browser-local. Exact evidence, prose-only proposals and manual acceptance: [review report](../testing/FORGE_SKILLS_REVIEW_20261216.md). No Solver production changes, migration or Git write in this review.
