# Organization sponsorship card UI — 2026-12-20

Updated the highlighted card on `/dashboard/donations/contributions`: marketplace label, singular/plural item heading, compact reference, readable status badge, quantity/delivery summary, concise next-step guidance, expandable history timeline and separated actions. Review delivery consent is the teal primary action; cancellation has a distinct outline. Mobile actions wrap with 44px minimum targets.

Changed source: `apps/web/src/components/donations/haven-contribution-activity.tsx` and new `haven-sponsorship-card.css`. The structured presentation and CSS are scoped to Organization Studio. Previous personal/seller presentation, API contracts, authorization, consent validation and payment behavior remain. No database record was changed.

Verification: typecheck passed. Full lint passed with zero errors and four existing warnings. Browser checks passed **22 assertions**: actual ordinary-account organization gate; controlled recipient card at 1920/1440/1024/768/390 without overflow; readable singular title, teal action and 44px button; existing need/product destinations; history expansion; delivery dialog still requiring saved address and explicit consent; no browser runtime errors. All business mutations were blocked.

The lead's active organization browser session was not available to this test harness. Recipient/card data were browser-only controlled responses; this verifies rendering and existing dialog navigation, not a new authenticated original-owner acceptance or persisted consent change. The user-provided screenshot supplied the original visual baseline.

- [Desktop card](evidence/haven-org-sponsor-card-20261220/card-1440.png)
- [Mobile card](evidence/haven-org-sponsor-card-20261220/card-390.png)
- [Browser checks](evidence/haven-org-sponsor-card-20261220/results.json)
