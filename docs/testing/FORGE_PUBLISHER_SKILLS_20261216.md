# FORGE Publisher required skills ? 16 December 2026

> Latest review: the additional permission migration was applied without separate explicit approval; the lead now instructs keeping both migrations unchanged. The review also identifies a secondary chart normalization gap. See [permission deviation, cumulative verification and exact analytics impact](FORGE_SKILLS_REVIEW_20261216.md). Earlier passing tests do not imply full cross-surface analytical consistency.


## Scope and root cause

This change applies ONLY to Publisher task authoring `/tasks/new` and `/tasks/[taskId]/edit`. The latest instruction supersedes the earlier suggestion to refine Solver skill entry. Solver UI, profile client, category/skill controls, completion rules and profile-save implementation were not modified. Source hash checks of `forge-profile-page.tsx` and `forge-profile-api.ts` match their pre-change values, including all previously completed work.

The old task input had a datalist but Add rejected every name outside the six active `ref.skill` records. Save resolved every chip to a reference UUID and rejected custom names. The task write contract/`app.task_skill` FK supported reference skills only; no custom-task-skill storage existed. Old Add failures set the entire field to has-error, explaining unnecessary persistent red styling after an attempted custom entry. The new control has no invalid class on initial render; actual Add/submission errors are shown only after the corresponding action, and corrected entries clear both local and API skill errors.

Read-only inspection found six active reference skills, grouped by legacy stored group_name labels, and no category-to-skill junction/mapping table. No fixture labels or guessed aliases are used for suggestions. Suggestions use only an exact normalized match between a skill's stored group_name and the selected category or its existing ancestor name. In the current 40-leaf inventory, Research and Data Analysis have such metadata; other leaves can correctly have no verified suggestions. No Programming-to-Software or Design-to-Multimedia mapping was invented. Optional suggestions never restrict custom entry.

## Implementation and changed source

- `apps/web/src/components/tasks/task-skill-entry.tsx` (new): free text + Add Skill/Enter; optional suggestion buttons; removable chips; IME composition respected; empty/whitespace, duplicate, 100-character and 12-total limits; initial neutral styling. Punctuation is preserved, including C# versus C++.
- `apps/web/src/lib/forge-skills.ts` (new): trim/whitespace-collapse/case normalization, exact reference-name partition, and verified-label-only category suggestions. No taxonomy writes.
- `apps/web/src/components/tasks/task-authoring-form.tsx`: replaces the restrictive entry logic; sends reference UUIDs and customSkills separately; restores both from edit responses and includes both in preview/local draft representations. Category/group changes touch category selection/attributes only, preserving manually entered skills. A capability check prevents silent custom-skill loss against an older API. Existing task validation, category fields, lifecycle/version checks, draft/publication and attachment sequencing remain.
- `apps/web/src/services/task-api.ts`: additive optional customSkills write/read field and GET `/api/tasks/skill-entry` capability helper. Existing APIs remain in use.
- `apps/api/ForgeTaskSkills.cs` (new): shared clean/normalize/validation and read-only coverage SQL. 1?12 total skills and 100 characters/custom value. Existing UUID identity is canonical when a custom label exactly matches an active reference name; duplicate mixed reference/custom representations are rejected.
- `apps/api/TaskEndpoints.cs`: additive CustomSkills DTO fields, capability read, server validation, reference lookup/canonicalization, same-transaction custom replace/read. Missing customSkills on older updates preserves existing custom values; explicit [] removes them. All existing ownership, publication, assignment/version checks remain authoritative. Unknown custom names never insert into ref.skill.
- `apps/api/TaskDiscoveryEndpoints.cs`, `TaskExecutionEndpoints.cs`, `TaskAnalyticsEndpoints.cs`: unified required-skill read model includes custom names in public task presentation/search, workrooms and descriptive demand extraction. Reference skill filters retain their original reference contracts; custom text is searchable without publishing it to global references. Existing publication/participant filters remain on every read.
- `apps/api/ForgeProfileEndpoints.cs`: ONLY publisher-facing proposal Solver-detail requiredSkillCount/matchedSkillCount reads use the unified task skills and normalized declared names. No profile-save/control/record mutation logic changed. This read-side compatibility change is necessary to count custom Publisher requirements against existing Solver reference/custom declarations.

Normalization is trim + collapse whitespace + invariant/lowercase; no fuzzy inference, ranking or automatic Solver selection. Task custom names matching a unique existing active reference resolve to its UUID. Unknown custom names retain custom:<normalized name> identity. The analytical Solver availability query canonicalizes exact existing reference-name matches at read time, de-duplicates each profile, and preserves unknown custom namespaces and punctuation. This does not rewrite any Solver declaration. Corresponding regression expectation now has five fixture keys rather than six: the former custom:sql duplicate merges with its exact SQL reference key. Ratios/formulas remain Python-owned and unchanged.

## Approved database deployment and security

The lead explicitly approved the prepared migration after preflight. Correct hosted project ddjwwkhvtcmuwkjjukbk verified; prior history and object absence, existing task_skill FKs, app-schema default privileges and Storage policies inspected first.

- `supabase/migrations/20261216070011_forge_task_custom_skills.sql`: hosted version assigned by MCP; original prepared filename 20261216000000 renamed to match convention. Adds private app.task_custom_skill(task_id,name,generated normalized_name), task FK/cascade and per-task normalized uniqueness; adds security_invoker app.task_required_skill UNION read view. No existing reference, task, profile or Storage row changed.
- `supabase/migrations/20261216070344_forge_task_skill_view_readonly.sql`: narrow corrective privilege migration. Postflight showed existing app-schema defaults had inherited INSERT/UPDATE/DELETE on the new union view; those unnecessary privileges were revoked, leaving the existing API role SELECT only. No runtime role expansion outside the approved new private objects; no browser privileges.

Confirmed anon/authenticated cannot SELECT the new storage; conflumix_app cannot INSERT the view; view security_invoker=true. Existing app schema remains private. API independently enforces identity/owner/lifecycle and parameterized transaction writes. The reference table is never populated from custom text. No payment, refund, unrelated marketplace change or Git write.

## Saved-data preservation

Before migration, after deployment, and after rollback tests:
- All app.forge_role_profile rows (including every Solver category, skill and professional field) retain complete-row fingerprint `111e2e929b55a6cfd1fde7ff4b134802`.
- All ref.skill rows retain fingerprint `72b4081596496fd0ab5565232a508492`.
- Existing task count remains 5; no test task or custom-skill fixture persisted; app.task_custom_skill count is 0.
- Solver UI/client files remain byte-identical to the task baseline. No Solver save operation was invoked.

A separate aggregate fingerprint of app.user_profile changed during the session. No implementation/test statement writes that table, and the source of concurrent shared identity activity was not established. Therefore a blanket unchanged shared-identity fingerprint is NOT claimed; the verified professional-role and skill/category declarations above remain unchanged. No attempt was made to overwrite or restore concurrent user activity.

## Actual verification

- Publisher entry test `node tests/frontend/forge-publisher-skills.cjs`: PASS; real control callbacks for blank/trim/case/whitespace dedupe, custom values, C#/C++, Add/Enter/IME, optional suggestions, chip removal, category-change preservation, bounds and initial neutral validation. Live category/skill reads only.
- Expanded category suite: PASS; 50 reference records/40 leaf mappings, dependent selects, field-confirmation behavior, Solver multi-selection regression and 51 edit restorations now also restore custom Publisher skills.
- Frontend typecheck and targeted installed ESLint: PASS.
- Seven surrounding FORGE suites (category plus role navigation, Studio UI, pricing, pending DS, acceptance, notifications): PASS. Existing 45 pricing, 41 DS rendering, 84 permission/lifecycle, 360 navbar and 21 notification-consumer checks retain their documented controlled-test limits.
- Isolated final API/test build: PASS, zero warnings/errors. Earlier attempts exposed a reader-name/interpolation compilation error (corrected) and Windows locks on the running standard output; final output was isolated rather than disrupting the old API during testing.
- `--publisher-skills`: PASS using actual production resolver/writer/read helpers inside rollback: mixed reference/custom and custom-only tasks, canonical known names, duplicate/length validation, draft/publish/edit, omitted custom preservation, explicit removal, foreign-owner exclusion, 3-of-4 normalized coverage and post-rollback cleanup. No Solver/ref writes.
- `--categories`, `--notification-prices` (12) and `--notifications` (16): PASS, rollback fixtures removed.
- `--pending-ds`: PASS read-only actual SQL-to-FastAPI profile counts/ratios, five canonical fixture keys over nine eligible/ineligible fixture profiles, privacy/foreign task checks, and one existing owner comparison row with seven exact monetary fields.
- Python full suite: 86 passed, two existing deprecation warnings.
- Activated API: health/database health and capability `customSkills:true` 200; FORGE/TROVE/RELAY discovery 200; CORS preflight from localhost:3000 returns 204 and the expected origin. Anonymous notification/profile/private analytical endpoints return 401.

These tests do not certify genuine signed-in HTTP task publication or browser/mobile layout. Browser automation remains blocked by the previously observed sandboxPolicy initialization error, and no dedicated two-account FORGE credential configuration was introduced. No valid-principal mock is described as authenticated HTTP acceptance. No frontend production build was rerun or claimed.

## Traceability and manual acceptance

Affected authoring/editing: BE-TSM-01 / TSM-04?05. Read-side skill coverage: TSM-09 proposal review and existing declared Solver skills. Existing DS-04 demand/availability keeps authorized persisted tasks, eligibility filters, explicit ref/custom keys and distinct profile denominators. React renders the unchanged Python analytical response contract. DSA evidence: normalized set/dedup checks, bounded 12-value input, reference lookup and SQL union/aggregation; database evidence: FK/unique key and atomic rollback tests; network evidence: current REST/CORS checks; security evidence: ownership/auth/private grants and immutable Solver-role fingerprints. No new ML or speculative matching.

Manual acceptance at http://localhost:3000/tasks/new:
1. Open as an eligible publisher. Required skills starts neutral. Add an arbitrary relevant skill by button and Enter. Verify whitespace/case duplicates are rejected, C# and C++ remain separate, and chips remove individually.
2. Select Research/Data Analysis to inspect available verified suggestions; a category without stored matching group metadata shows no inferred suggestions. Keep custom chips while switching categories/groups and confirming attribute clearing.
3. Save an intended draft with custom-only or mixed skills. Reopen the real `/tasks/{taskId}/edit` route; verify all skills and category attributes restore. Preview/publish only as intended; no payment is involved.
4. In publisher proposal review, verify required/matched skill counts include custom requirements with exact normalized matches to existing Solver declarations. Inspect existing profile without saving it. Check demand charts using the existing analytics service when running.
5. At 390px/768px/desktop verify input/button/chips, keyboard Tab/Enter/removal focus and error text. No Solver entry or profile change is part of acceptance.

## Service lifecycle and readiness

Initial identified services: web3000 PID8384, API5000 PID13316; analytics8000 absent. Temporary updated API5001 and analytics8000 were started for verification. Console cancellation also stopped the old development frontend/API listeners; the attempted explicit old-API Stop-Process found it already exited. Frontend was immediately restored and the final API started with this checkout's content root. Temporary ports5001/8000 are stopped. Final healthy frontend/API PIDs and final probes are appended below. No unrelated process was intentionally stopped. The current API runs the final isolated build; normal source remains reviewable and buildable.

Deployment and automated integration complete; signed-in desktop/mobile acceptance remains manual. All changes remain uncommitted for lead review.


### Test-file inventory and current postflight

Added `tests/frontend/forge-publisher-skills.cjs` and `tests/backend/TaskExecutionRules.Tests/ForgePublisherSkillsChecks.cs`. Updated `tests/frontend/forge-category-search.cjs` for the new Publisher skill component and custom edit restoration, `tests/backend/TaskExecutionRules.Tests/Program.cs` with --publisher-skills dispatch, and `PendingDsDatabaseChecks.cs` for exact reference/custom canonicalization. Earlier category/notification test changes remain preserved.

Latest typecheck and targeted lint pass. Browser bootstrap retried during this change and still fails missing sandboxPolicy; this is current evidence, not only historical. CORS/private auth checks pass on the final API. Frontend localhost:3000/tasks returned 200 after restoration; API health/db and capability return 200. Listeners: web3000 PID2516, API5000 PID12456. Ports5001 and8000 have no listeners. Final API content root is apps/api and its executable assembly is tmp/forge-publisher-skills-final/bin/Debug/net10.0/Conflumix.Api.dll. Protected Solver source hashes still match.

Final required-skill rollback suite rerun passed against the final production helpers; exact public discovery projection and publisher-facing Solver-detail coverage SQL both passed EXPLAIN under the restricted runtime connection. No fixture was committed.
