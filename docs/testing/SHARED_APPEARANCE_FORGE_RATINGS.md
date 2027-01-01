# Shared appearance and FORGE ratings — 2026-12-25

## Implementation and approval status

Working-tree implementation on the existing `main` branch. Nothing staged, committed,
pushed, merged or deployed. No database migration, permission change or marketplace
record mutation has been performed. This is **not full acceptance**: authenticated
appearance persistence awaits lead-approved schema application and API deployment;
backend and browser acceptance are blocked by the environment described below.

## Shared architecture and palette

`app/layout.tsx` installs one `ThemeProvider` around the existing feedback/navigation
providers. `lib/theme.ts` owns the three-value allowlist, guest-cookie parsing,
resolution and safe pre-paint script. `lib/server-theme.ts` reads the guest cookie
or the authenticated preference through the existing API before root rendering.
System Default resolves via the browser’s `prefers-color-scheme` before paint and
responds to subsequent media changes without a page reload. Only the root theme
attribute suppresses the expected System Default hydration difference.

The existing Light palette and every modified legacy CSS declaration retain their
original Light fallback. Dark overrides extend the existing CSS variables in
`app/appearance.css`: page `#10191C`, surface `#182428`, subtle surface `#223236`,
primary text `#EEF5F4`, secondary `#BFCECF`, muted `#A2B6B9`, border `#3B5055`,
strong border `#536B70`, interactive border `#89A9AC`, foreground teal `#83D4D4`.
Rating gold is `#936600` in Light and `#F3CA68` in Dark. Success, warning, error,
information and chart-grid tokens have coordinated Dark values in the stylesheet
and UX brief. Brand button fills, Signal Orange, Neue Montreal declarations,
marketplace accents, official images and layout rules remain intact.

Hardcoded neutral surface/text/border declarations in shared and marketplace CSS
now use semantic variables with exact Light fallback values. Translucent panels
keep their opacity with a Dark RGB token. Existing variable-based components inherit
the palette. SVG text/FORGE gridlines and shared Recharts tooltip/grid treatment are
theme-aware. This is source coverage, not proof of visual acceptance of every chart,
logo, date picker, sidebar, modal or marketplace state.

## Preferences and database boundary

Account Settings includes three native radio preview cards. A compact labelled
Appearance selector in the existing public footer also exposes the shared provider
to guests. Guests persist only an enum in `conflumix-guest-appearance`, a first-party
cookie lasting one year, SameSite=Lax, Path=/, Secure on HTTPS. No account IDs,
tokens, contact data, reviews or business facts are stored in that cookie.

Authenticated reads/writes extend the existing authorized and rate-limited
`/api/account/profile` group with `/appearance`. The server derives the account ID;
the request cannot choose another account. Reads are private/no-store. Invalid
values are rejected. Writes update only that account’s shared settings row and
return the persisted enum. Successful saves broadcast the existing account-change
event, allowing Settings to refresh its shared-row version without discarding
unsaved locality/privacy input. Failed saves revert appearance and show the error.

Repository schema inspected: `20261128000003_identity_and_account.sql` defines the
private `app.user_setting` table, with privacy, locale, timezone and notification
fields but no appearance field. Existing private profile reads join that table and
use the combined profile/settings `xmin` version. No browser database client or
new review infrastructure is introduced.

Exact proposed SQL: [`SHARED_THEME_PREFERENCE.sql`](../database/proposals/SHARED_THEME_PREFERENCE.sql).
It adds one non-null `theme_preference` column, default `light`, with a three-value
CHECK constraint, without grants or RLS changes. It remains outside automatic
migration history. **Lead approval is required before application**, as requested.
Before application, inspect hosted migration history, actual columns/constraints,
runtime grants and policies; hosted state has not been verified in this session.
Until applied, reads safely default to Light and saves return an explicit 503,
then roll back the local selection rather than reporting false persistence.

Login restores the authenticated account preference, never the guest’s preference;
new accounts default to Light. Logout restores the browser’s independent guest
preference. Auth changes, stale request guards and focus refresh preserve account
isolation. A saving preference cannot be overwritten by a concurrent focus read.
Cross-device restoration uses the database after migration/API deployment; no live
cross-device persistence claim is made. An unavailable API falls back to Light on
server rendering, so offline saved-account first-paint behavior is not guaranteed.

## FORGE ratings and genuine data

`StarRatingInput` replaces the completion publisher rating selector and the
completed-workroom participant feedback selector. Five native radios provide
keyboard/touch selection, named 1–5 values, hover preview, a selected marker,
descriptive feedback, focus and disabled states. Required completion ratings
cannot be cleared; existing optional written-only solver feedback is preserved.
Review submission remains explicit through the existing buttons, busy states,
success/errors, authorization, completion/participant checks and duplicate guard.

`RatingStars` renders five full/partial/empty graphical stars, an accessible label
and one-decimal numeric average. Fractional fill uses the unrounded actual value.
Unrated profiles show empty stars and “No reviews yet”; written-only reviews are
distinguished from numerical ratings rather than assigned a fabricated score.

Manage Profile and both Studio overviews render `ForgeRatingOverview`, which uses
the existing role-specific Studio endpoint. Existing reputation SQL retains
completed assignments, subject account and opposite participant/role filtering.
New response fields supply total published review count and the ten most recent
published reviews, while existing `count(rating)`, `avg(rating)` and five-bin
distribution remain authoritative. Written-only reviews count toward total reviews
but not the mean/distribution denominator. Publisher and solver means remain
separate. The solver professional card also exposes total published review count.

Shared graphical stars appear in workroom reviews, account FORGE feedback,
solver proposal/professional cards, Manage Profile, Studio overviews and existing
public-profile FORGE averages. The pre-existing shared relationship review card
already has graphical integer stars and remains intact. No absent task-detail
rating data, review records or localStorage ratings were invented.

Existing backend `ExecutionInput.Rating` is `int?`; `TaskExecutionRules.ValidFeedback`
checks 1–5, publisher-required/solver-optional semantics and comment limits.
Existing review endpoints and database duplicate/self-review/lifecycle safeguards
were preserved. Shared-account appearance enum boundary tests were added to the
existing backend checks. Backend execution and genuine invalid/duplicate review
acceptance remain unverified here because the .NET SDK is missing.

## UX brief and traceability

The existing `docs/UI/UX_brief.md` is retained and expanded in its brand palette,
FORGE identity, forms/controls, accessibility, charts, component architecture,
persistence and Definition of Done sections. The contents links are updated and
scaffold-era component-preservation claims in section 30 are corrected. It records
actual token values, System Default, guest/account precedence, approval limitations,
hover/selection/fractional/empty behavior and required responsive acceptance.

Scope maps to shared account/profile/settings and review pages (USER-01/02/03/08)
and existing FORGE TSM-08/09 reputation/Studio surfaces. Existing descriptive SQL
mean/count/frequency calculations are reused. No predictive score, new Python
analytics pipeline or additional academic-completion claim is introduced; the
separate Enhancement source was not newly verified in this session.

## Executed verification

| Check | Result |
|---|---|
| Frontend TypeScript | Passed, including the final standalone check and final production TypeScript phase |
| Full frontend lint | Passed; final touched theme/settings/overview modules also passed focused lint with no warnings. Full run: zero errors; five pre-existing warnings in reviews-page, resource-preview, product-browser, reuse-browser and listing-management |
| `shared-theme-ratings.cjs` | 111 assertions passed: Light/Dark/System bootstrap, invalid enum/cookie fallback, native radio markup, exact integer selection, descriptions, fractional fill, empty stars, actual review/rating denominators, all modified legacy CSS Light declaration equivalence and 19 Dark semantic foreground/background contrast pairs |
| `shared-theme-lifecycle.cjs` | Passed controlled provider/service integration: immediate selection, payload, system changes, focus/save race, rollback, stale-account isolation, logout/login, independent guest cookie and uncached server preference/failure paths |
| `forge-css-recovery.cjs` | 25 existing stylesheet/root-import/responsive contracts passed; compares original Light fallback where tokenized |
| `forge-role-navigation.cjs` | Existing role combinations and lifecycle/isolation checks passed |
| `shared-account-render.cjs` | 13 existing ready/empty/loading/error and review/financial semantic render cases passed |
| `git diff --check` | Passed |
| Production build | Passed on final application source: compile, TypeScript, 119/119 static-generation jobs, optimization/tracing and route output; exit 0 |
| Backend build | Attempted `dotnet build apps/api/Conflumix.Api.csproj --no-restore`; blocked: installed runtime reports no .NET SDK |
| Backend/integration review submission tests | Not run: API unavailable, SDK absent; no live review was created |
| Browser baseline/responsive/hydration acceptance | Blocked: mandatory browser bootstrap failed with `codex/sandbox-state-meta: missing field sandboxPolicy`; no fallback browser automation used |

Controlled test fixtures are synthetic test-only observations, never application
reviews or persisted ratings. Token contrast assertions do not constitute a full
page-level accessibility audit.

## Remaining acceptance and service status

- Obtain lead approval for the exact proposed SQL, inspect hosted state, apply
  through the approved database workflow and rebuild/start the updated API.
- Run backend build and existing TaskExecutionRules/SharedAccount suites using a
  .NET 10 SDK; verify actual account persistence, isolation, defaults, multi-device
  restore, integer/invalid ratings, duplicate prevention, self/unrelated reviewer
  rejection and completed-task eligibility against genuine authorized test flows.
- Restore the browser connection and compare Light/Dark/System across all four
  marketplaces, auth, cart, settings, both FORGE studios, HAVEN Studio/sidebar,
  modals/forms and analytics. Check contrast, original logo legibility, loading,
  errors, disabled states, first paint and hydration at **1920, 1440, 1024, 768,
  390 px**. None of those five widths is marked visually accepted in this session.
- Local web port 3000 returned HTTP 200. Analytics port 8000 returned
  `{"status":"ok"}`. API port 5000 was not listening. The attempted dev launch
  detected an existing CONFLUMIX Next server and exited; no duplicate persistent
  development service was started, and existing services were not stopped.

## Final verification status

The final production build completed successfully with exit 0. It compiled in 90 s,
completed TypeScript in 13.5 s and generated all 119 static-generation jobs before
finishing optimization/tracing. Routes with the root appearance cookie are dynamic
and server-rendered on demand. The existing multiple-lockfile/workspace-root warning
remains; dependency/configuration cleanup was not included in this feature.

The final theme/rating test run passed all 111 assertions; lifecycle/service
integration and the 25 FORGE stylesheet contracts also passed after final source edits.
Final focused ESLint passed without warnings. Earlier full lint passed with only the
five existing unrelated warnings listed above. The production build's generated
`next-env.d.ts` imports were returned to their original development paths afterward,
leaving no unrelated generated-file diff. No temporary development service remains
from this task; existing web and analytics services remain available.

## Changed files

- `apps/api/AccountProfileEndpoints.cs`
- `apps/api/ForgeProfileEndpoints.cs`
- `apps/web/src/app/appearance.css`
- `apps/web/src/app/forge.css`
- `apps/web/src/app/globals.css`
- `apps/web/src/app/layout.tsx`
- `apps/web/src/app/public.css`
- `apps/web/src/components/account/account-navigation.css`
- `apps/web/src/components/account/account-settings-page.tsx`
- `apps/web/src/components/account/exchange-activity.css`
- `apps/web/src/components/account/forge-feedback-content.tsx`
- `apps/web/src/components/account/public-user-profile.tsx`
- `apps/web/src/components/account/saved-addresses.css`
- `apps/web/src/components/account/shared-account-layout.css`
- `apps/web/src/components/donations/contributor-workspace.css`
- `apps/web/src/components/donations/donation-resource-card.css`
- `apps/web/src/components/donations/haven-financial-card.css`
- `apps/web/src/components/donations/haven-fulfillment.css`
- `apps/web/src/components/donations/haven-layout.css`
- `apps/web/src/components/donations/haven-management.css`
- `apps/web/src/components/donations/haven-matching.css`
- `apps/web/src/components/donations/haven-needs.css`
- `apps/web/src/components/donations/haven-participation-dialog.css`
- `apps/web/src/components/donations/haven-personal-history.css`
- `apps/web/src/components/donations/haven-presentation.css`
- `apps/web/src/components/donations/haven-resources.css`
- `apps/web/src/components/donations/haven-sponsorship-card.css`
- `apps/web/src/components/donations/matching-analytics.css`
- `apps/web/src/components/donations/organization-analytics.css`
- `apps/web/src/components/donations/organization-profile.css`
- `apps/web/src/components/donations/organization-workspace.css`
- `apps/web/src/components/donations/organization.css`
- `apps/web/src/components/donations/trove-haven.css`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/components/system/location-selector.css`
- `apps/web/src/components/system/searchable-choice.css`
- `apps/web/src/components/system/star-rating.tsx`
- `apps/web/src/components/system/theme-provider.tsx`
- `apps/web/src/components/tasks/forge-count-chart.tsx`
- `apps/web/src/components/tasks/forge-grouped-bar-chart.tsx`
- `apps/web/src/components/tasks/forge-profile-page.tsx`
- `apps/web/src/components/tasks/forge-rating-overview.tsx`
- `apps/web/src/components/tasks/forge-studio-page.tsx`
- `apps/web/src/components/tasks/posted-tasks.css`
- `apps/web/src/components/tasks/solver-professional-card.tsx`
- `apps/web/src/components/tasks/task-discovery.css`
- `apps/web/src/components/tasks/task-feedback-panel.tsx`
- `apps/web/src/components/tasks/task-workroom-page.tsx`
- `apps/web/src/lib/server-theme.ts`
- `apps/web/src/lib/theme.ts`
- `apps/web/src/services/forge-profile-api.ts`
- `docs/CONFLUMIX_SECURITY.md`
- `docs/UI/UX_brief.md`
- `docs/backend-flow.md`
- `docs/data-science/IMPLEMENTATION_CHECKLIST.md`
- `docs/database/SHARED_ACCOUNT_VERIFICATION.md`
- `docs/database/proposals/SHARED_THEME_PREFERENCE.sql`
- `docs/frontend-flow.md`
- `docs/structure.md`
- `docs/testing/SHARED_APPEARANCE_FORGE_RATINGS.md`
- `tests/backend/SharedAccount.Tests/Program.cs`
- `tests/frontend/forge-css-recovery.cjs`
- `tests/frontend/shared-theme-lifecycle.cjs`
- `tests/frontend/shared-theme-ratings.cjs`
- `workflow.md`


## Visual dictionary superseded — 2026-12-26

The provisional palette and exact-Light-fallback testing described above are historical. The official [Deep Teal Graphite handover](DEEP_TEAL_GRAPHITE_HANDOVER.md) and updated UX brief govern the current semantic palette, logo mastheads, accessibility mappings and verification status. Existing review/persistence implementation remains in place; no migration has been applied.
