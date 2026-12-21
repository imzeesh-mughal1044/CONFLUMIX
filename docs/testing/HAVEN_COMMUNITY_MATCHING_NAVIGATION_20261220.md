# Community RELAY contributor matching navigation — 2026-12-20

## Defect and correction

The public need detail's **Review matching opportunities** link unconditionally targeted `/dashboard/donations/matching`. That route defaults to organization matching, whose API correctly rejects a contributor without an eligible organization. Its organization-profile action then leads to organization registration. The contributor opportunity endpoint itself already accepted the authenticated community owner. Personal listing rows also lacked a direct, listing-specific matching action.

Personal **My Listings** now offers **View Matched HAVEN Needs** on active, available community listings. It opens `/account/reuse/listings/haven?tab=matched&listingId=<owned-listing-id>`. That workspace filters the already owner-authorized response to the selected listing. **HAVEN Contributions → Matched HAVEN Needs** continues to show all the contributor's own community opportunities.

**View Need** opens existing public need details with an allowlisted contributor workspace and UUID navigation context. The public detail provides **Return to Matched HAVEN Needs**, **View Matched HAVEN Needs** and, for the selected community opportunity, **Donate Item**. Donation and close-form links preserve the originating listing filter. Refresh retains context through URL parameters. Arbitrary destinations and organization workspace hints are not accepted; hints confer no privileges.

TROVE and professional RELAY public-need links preserve their respective contributor workspaces. Independent public need visitors return to the existing donor matched workspace. Organization-owned details retain their organization matching destination. Generic contributor matching errors/sign-in links no longer route to organization profile/default organization matching.

## Changed source

- `apps/web/src/services/haven-workspace.ts`: closed navigation context and contributor URL helpers.
- `apps/web/src/app/donations/needs/[needId]/page.tsx`: parse navigation hints server-side for public details.
- `apps/web/src/components/donations/haven-needs.tsx`: separate public contributor return/actions from organization controls.
- `apps/web/src/components/reuse/manage-reuse-listings.tsx`: explicit eligible personal-listing action.
- `apps/web/src/components/donations/relay-haven-workspace.tsx`: selected-listing view, **View Need**, scoped donation/return links.
- `apps/web/src/components/donations/trove-haven-workspace.tsx`: preserve TROVE context through **View Need**.
- `apps/web/src/components/donations/haven-matching.tsx`: contributor-safe public need/error/sign-in destinations.

No API, database, authorization, payment, matching formula, notification producer or CSS changes. UI/UX brief and installed UI/UX Pro Max guidance were used; existing cards, actions, responsive layout and marketplace styling are retained.

## Authorization verification

Existing `HavenRelayEndpoints.ReadRelayOpportunities` requires an active authenticated actor, opportunity seller ownership, actual listing ownership and community/professional ownership mode. `HavenWorkspaceScope.Listing` and forced community physical contribution routes preserve scope. Physical source resolution revalidates eligibility, status, ownership and available quantity; confirmation remains an explicit separate operation. Organization matching and owner need/document routes remain protected.

Read-only authenticated regressions use `rehan1159ravian@gmail.com` with no organization and no Studio eligibility. The existing laptop `615baf07-f8f5-54bb-806f-a6b1042e77d6` remains quantity one; opportunity `58bd32d3-1657-4b38-b7e9-f6829bec940c` remains eligible for need `614976da-ae93-4a35-8faf-bba8110136fd`. The need remains eight requested/outstanding. No matching requirement was relaxed.

## Final verification

- API build passed with zero warnings/errors, using an isolated output directory so the running API remained available. No backend source changed.
- Final frontend typecheck passed. Full lint passed with four pre-existing warnings outside the touched files; final changed-file lint passed without warnings/errors. Production build was not requested or rerun for this correction.
- Thirteen authenticated read-only API assertions passed: no organization/Studio eligibility, owned listing and eligible community opportunity, one-unit maximum, professional RELAY/TROVE isolation, protected organization matching/private need, public need access, physical source authorization, correct notification destination and denial to another existing authenticated account. No mutation endpoint was tested.
- Thirty-one passing browser assertions across focused runs cover real My Listings → listing-specific matching, score/quantities, no organization requirement, refresh, **View Need**, public need return context and refresh, mobile public details, **Donate Item**, fixed recipient, physical-only mechanism, maximum one, close-form return, organization API error/Studio gate, professional isolation/return, TROVE return and independent donor matching. Personal listing actions fit 1440/768/390/360 pixels; no runtime errors or attempted operational writes in the completed focused checks.
- The initial organization UI assertion selected the framework route announcer instead of the application's alert; the scoped application-alert check passed and displayed **Complete your active organization profile first**. An extended multi-workspace tour timed out awaiting My Listings at its final step; the fresh-session My Listings action and four-width check passed. Initial development reload/rate-window attempts were retried without changing API limits. These intermediate failures are retained in the operational logs rather than reported as passing complete tours.
- Final public API recheck: listing active/available, personal pathway, quantity **1**; need published, version **1**, requested **8**, received/reserved **0**, remaining **8**. Existing matching score, ownership and notification contract are unchanged.
- Final service health: HTTP 200 on web 3000, API 5000 and analytics 8000. Existing processes remain running; no services were started, stopped or restarted during this correction.

No blocker remains for the corrected community path. A positive organization-owner browser session was not available; organization denial was tested with the genuine contributor account, and organization-owner code/authorization was retained. The Phase 4 donation/claim/physical handover remains intentionally unsubmitted.

Operational evidence lives under `.tmp/community-navigation/`; it contains no retained passwords or access tokens. `final-browser-evidence.json` distinguishes the focused passing assertions from intermediate tour limitations. This task performs no donation/claim/consent submission, record creation, migration, payment or Git operation. The external HAVEN testing reference includes the corrected Test 9 route.
