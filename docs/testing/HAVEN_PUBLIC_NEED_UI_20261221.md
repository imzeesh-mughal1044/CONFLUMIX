# HAVEN public need details UI correction — 2026-12-21

Page: `/donations/needs/8c7a4bfb-d3a1-4078-b636-26fcb7714e3d` (HAVEN-DEMO-05).

The previous title was constrained to 24 characters per line, and requirements, progress, history, sponsorship options and contribution actions formed one long desktop column. The updated public view uses a wider title, joined organization summary, consistent quantity cards, requirements alongside contribution/progress/history cards, and separate TROVE/RELAY sponsorship panels. Phone layouts stack cards and bring contribution actions before the requirements. Existing chart SVGs, quantity meanings, actual data and destinations are retained. The redundant nested public `main` landmark was removed.

Changed source:

- `apps/web/src/components/donations/haven-needs.tsx`: presentation grouping and public wrapper; existing data fetching, owner controls and contribution destinations retained.
- `apps/web/src/components/donations/haven-need-detail.css`: styles scoped to `.haven-need-detail--public`; Studio and discovery styles remain outside this scope.

Verification:

- Frontend typecheck passed; targeted ESLint passed.
- Live public browser inspection at 1920, 1440, 1024, 768 and 390 pixels: no document horizontal overflow or browser runtime errors.
- Requirements, progress and history anchors remain unique. Contribution URL retains the exact need ID.
- Actual page shows requested 5 items, received 0, remaining 5; sponsorship options honestly show no enabled products.
- No mutation requests were sent. No authentication, database, payment, migration or Git operation was required. Authenticated owner actions were not exercised for this public presentation change.
- Existing services on ports 3000, 5000 and 8000 were reused; no service was started or stopped.

Evidence: [before](evidence/haven-public-need-20261221/before.png), [desktop after](evidence/haven-public-need-20261221/after-1440.png), [phone after](evidence/haven-public-need-20261221/after-390.png), [browser results](evidence/haven-public-need-20261221/results.json).
