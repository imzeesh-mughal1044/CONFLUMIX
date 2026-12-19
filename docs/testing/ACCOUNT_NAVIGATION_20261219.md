# Shared account navigation — approved three-layer organization

Implementation window: 18–19 December 2026. Scope: navigation organization only, on the existing `feature/shared-profile-activity-transactions` working tree. Earlier uncommitted account implementation was preserved. No Git mutations, route removals, database migrations, API/business-rule changes or new onboarding requirements.

## Final structure

1. **Personal Account**, identical definitions for the desktop dropdown, mobile drawer and shared account context bar: Personal Dashboard, My Profile, My Activity, Orders & Transactions, Reviews & Feedback, Saved Items, Exchange Activity, Notifications, My Insights, Account Settings.
2. **Marketplace context** retains existing marketplace navigation. RELAY listings, buying/incoming offers and reservations are reached there; professional management remains in its existing Seller Center. The shared personal context bar is excluded from RELAY account routes so it does not stack a second, misleading account menu over RELAY participation navigation. All original routes are retained. HAVEN's contextual link array, Organization Studio sidebar, forms, CSS and marketplace layouts were not edited in this change.
3. **Your Workspaces**, a separately labeled account-dropdown/mobile group: eligible TROVE Seller Center, RELAY Seller Center, FORGE Publisher Studio, FORGE Solver Studio and HAVEN Organization Studio. Any combination can coexist. The existing role-aware dashboards remain their destinations; no new dashboard was created. The existing FORGE-specific desktop Studio control remains in FORGE context.

Separate **Explore** links retain Start Selling and general Marketplace Insights. The latter is also accessible from the shared footer. Sign Out remains a separate account action. No commercial offer/reservation mechanism was added to community listings.

## Personal versus general insights

Inspected `/insights`, `MarketplaceInsightsPage` and its data service: it is general marketplace analysis and still includes public/browser-local prototype records. It is not presented as personal persisted analytics. Existing authenticated account analytics are already rendered on `/account/orders`; **My Insights** links to `/account/orders#account-insights`. Only a section anchor was added to that existing analytical component. Calculations, datasets and service behavior are unchanged. Active states distinguish the anchor from ordinary Orders & Transactions navigation.

## Eligibility, state and accessibility

`useWorkspaceNavigation` reuses existing authenticated profile/seller-mode reads and HAVEN organization eligibility. Seller shortcuts require existing seller workspace eligibility plus the active per-mode store/participation result. FORGE uses the existing completed-role policy, now loaded for account menus across contexts. HAVEN uses the server's existing `eligible` response, preserving completion/membership/suspension policy without adding verification requirements.

Requests use account/session generation guards; an old account's seller/organization snapshot is not rendered for a new session. Focus, account invalidation, cross-tab invalidation and menu opening refresh access. Loading, no activated workspaces and lookup failure are separate states; failures offer retry. Backend authorization remains authoritative. These client checks do not grant permissions.

`AccountNavigation` renders shared definitions for both menus. Its scoped stylesheet reuses existing brand/surface/text/border/accent tokens, inherited typography, existing icons, 44px targets and the existing 8/14px radius language. The existing dropdown shadow is retained. Subtle section headings/dividers separate account links and workspaces. Active links, hover and visible keyboard focus match the existing theme. The bounded dropdown scrolls internally, fits the viewport and closes on navigation, Escape, outside pointer and mobile-menu opening. Escape restores trigger focus. No global token/theme replacement or HAVEN stylesheet edits.

## Changed files for this navigation task

- `apps/web/src/services/shared-navigation.ts`
- `apps/web/src/components/public/public-shell.tsx`
- `apps/web/src/components/account/account-navigation.tsx` (new)
- `apps/web/src/components/account/account-navigation.css` (new, scoped shared-menu rules)
- `apps/web/src/components/account/use-workspace-navigation.ts` (new)
- `apps/web/src/components/account/account-analytics.tsx` (navigation anchor only)
- `tests/frontend/account-navigation.cjs` (new)
- `tests/frontend/account-navigation-browser.cjs` (new)
- `tests/frontend/shared-notification-navigation.cjs` (fragment-aware route validation)
- `tests/frontend/forge-acceptance-regressions.cjs` (new shared-menu adapter/assertions; existing FORGE coverage retained)
- This report, `docs/frontend-flow.md`, `docs/structure.md`, `docs/security/SECURITY_IMPLEMENTATION_TRACKER.md`, `workflow.md`.

Other working-tree changes visible in Git status predate this navigation request and are not new navigation scope.

## Verification and limits

- Frontend typecheck passed. Full lint passed with zero errors and the same four pre-existing warnings.
- **576 assertions** passed across 32 workspace-role combinations, rendered destinations, neutral personal links, existing route files, anchor/active states, failure versus no-role state and prefix isolation.
- **12 controlled browser checks** passed using the actual PublicShell, account-menu component and seller/HAVEN workspace hook with explicitly mocked identities/APIs. These cover ordinary/multiple roles, all five workspace links, internal scrolling, desktop/mobile parity, Escape/focus, Enter/Tab, outside click, link dismissal, personal insights, lookup failure/recovery, delayed account-switch responses and logout. Screenshots at 1920/1440/1024/768/390 were inspected; positioning and no horizontal overflow passed. Artifacts: ignored `tmp/navigation-review/browser-results.json`, `dropdown-*.png`, `dropdown-workspaces-mobile.png`, `mobile-drawer.png`.
- Existing shared notification/navigation tests passed, including stale account isolation, refresh coalescing, failure preservation and broadcast/logout behavior.
- Existing FORGE cumulative render/contract suite passed, including 360 shared-header contexts, 84 role/lifecycle cases, feedback/Studio and download handling.
- The isolated production build reached the route table and exited 0, but emitted `ENOSPC` file/cache errors. It is **not certified as a clean production build**. A no-filesystem-cache retry stopped making progress and was cancelled; only this task's generated isolated `.next` output was removed. No application configuration or live build directory was changed for this workaround. A clean build remains to be rerun with sufficient disk capacity.
- A fresh live multi-marketplace visual rerun timed out waiting for `/reuse` network-idle. The old `tmp/shared-testing/visual-results.json` predates this navigation change and is not counted as current evidence. Controlled navigation results above are current. The in-app browser connection failed on environment `sandboxPolicy` metadata; the existing local Chrome/Playwright test approach was used.
- No approved demo account directory is available. Genuine authenticated eligibility, two real account switches, HAVEN organization/need/matching screens and full marketplace business workflows were not replayed. No payments, refunds or test business records were created. Do not equate controlled identity fixtures with authenticated acceptance.

## Service lifecycle and manual review

The existing developer-owned web process on 3000 and API process on 5000 were reused and never stopped/restarted by this task. No service was started on 8000. Isolated build/test processes were task-owned; no additional application listener was started. Final occupied-port/health evidence is recorded in the dated workflow entry.

Manual review: sign in as an ordinary account and as accounts with each existing workspace combination. Confirm the neutral universal list and direct Exchange Activity access; open RELAY navigation for every relocated destination; compare desktop/mobile workspaces; verify My Insights reaches personal analytics and Marketplace Insights remains general. Check short viewports, internal scroll, Tab/Shift+Tab/Enter/Escape/outside click, sign-out and account changes. Recheck HAVEN Studio/sidebar/forms and existing marketplace flows with approved accounts, and rerun the production build after disk capacity is restored.
