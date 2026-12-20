# Unified category cards ? 20 December 2026

## Scope and design

**Latest centered refinement supersedes older presentation/verification details below.** Tiles now place icons above names without chevrons. Shared `category-grid.tsx` uses responsive initial limits8/9/12, stable populated-first ordering and View all/Show fewer; zero-count categories remain accessible. Explicit UUID/slug mappings replace runtime keyword matching. TROVE now retains zero-count roots. Controlled20 cases pass at all five requested widths. The isolated production build passes after adding the required Suspense boundaries to RELAY editor route adapters. Latest full live run captured20 geometry cases but timed out navigating the final HAVEN category; standalone HAVEN five-width/filter verification passed. Do not treat earlier live passes as full acceptance of the latest refinement. See [consolidated final verification](SHARED_PLATFORM_FINAL_VERIFICATION_20261220.md) for current results and unresolved integration failures.

Read AGENTS.md, UX_brief.md and installed Next Link/page documentation. Read-only Supabase taxonomy inspection found232 active records across TROVE, RELAY, FORGE and HAVEN. No category names, IDs, hierarchy, records, database permissions or migrations changed. Lucide is not installed; the implementation follows the existing inline outline-SVG icon pattern instead of introducing a dependency.

`category-icon-map.ts` stores visual metadata by stable marketplace/category UUID, with slug lookup and a name alias for the existing RELAY category API (which exposes names). It is not a replacement taxonomy or list of records to render.232 current IDs have assigned icons; custom/unmapped categories get a neutral package outline. Existing category visibility and hierarchy selection are retained.

`CategoryCard` supplies one accessible link, decorative26px outline icons at stroke1.8,48px subtle brand-token icon surfaces, consistent borders/radius/padding, restrained hover/focus, readable wrapping and smaller count text. Responsive grids use five columns on wide desktop, four normally, three at tablet widths and two on mobile. CSS is scoped to the new public category components. No gradients, emoji, fake badges or new palette/library.

## Integration and data

- TROVE landing: existing parent/positive-count selection, IDs/slugs, category names, productCount and browse URLs retained.
- RELAY landing: existing category records/counts and name-based browse URL retained. Locality grids remain separate.
- FORGE landing: existing category groups/slugs retained. Each total is read from existing public task discovery with the same category filter and pageSize1. Count retrieval failures are null/unavailable, not zero; retry is provided. Counts are public tasks under existing endpoint rules, not claims about completed work or demand.
- HAVEN landing: a compact native resource-need category section follows the existing resource/need teasers, preserving their priority and placement. Categories come from the existing need-options API; counts are existing public need-discovery totals scoped by categoryId. Real zero, failure and loading are separate. Unavailable counts have retry. Resource offers are not added to need counts.
- HAVEN public need route accepts categoryId into the existing list's initial selected filter. Previously the list ignored this query parameter, so a visual link alone would not filter records. Studio usage defaults to its prior empty selection; no control, form, sidebar or workspace stylesheet was redesigned.

Forms/dropdowns remain controls, not visual card replacements. Custom categories remain backend-owned; the metadata map never creates or renames them.

## Changed files for this task

New: `apps/web/src/components/public/category-card.tsx`, `category-card.css`, `category-icon-map.ts`; `apps/web/src/components/donations/haven-category-section.tsx`; `tests/frontend/category-cards.cjs`, `category-cards-live.cjs`.

Adapted: product-landing.tsx, reuse-landing.tsx, task-landing.tsx, donation-landing.tsx, haven-needs.tsx and the public donations/needs/page.tsx adapter. Existing ongoing BE-SHR-04/05 edits were preserved. This change adds no migration, business-state transition or analytical formula.

## Actual verification

- TypeScript and changed-file ESLint passed, exit0.
- Controlled real-component test:20 mode/viewport matrices at1920/1440/1024/768/390, covering all232 mapped IDs plus custom fallback, zero/unavailable states, long names, correct SVG dimensions/stroke, keyboard focus, no nested controls and no horizontal overflow. These are labelled fixtures, not genuine marketplace records.
- Live guest test saved20 route/viewport geometry cases across all four landing pages, with actual API-provided names/counts or explicitly unavailable counts; no tested document/card overflow. Full navigation completion is recorded below. No authenticated browser acceptance is claimed.
- Existing HAVEN eligibility/navigation regression passes;576 shared-account role/navigation checks pass.
- Approved OrganizationShell, organization-workspace.css and haven-navigation-state source match HEAD after newline normalization.
- In-app browser bootstrap remains unavailable (missing sandboxPolicy connection metadata); the existing installed Chrome/Playwright harness was used. No service restart, credential bypass or business write was performed.
- A first live run captured all20 layouts but timed out while the cold HAVEN browse route compiled. Its test also attempted selecting an option; the final test instead waits for the actual control and asserts the initial selected category without changing it. A subsequent run encountered a transient missing category section. These preliminary runs are not claimed as full navigation passes. The final rerun writes geometry and final result files separately.

Before evidence: existing pre-category landing captures under `tmp/shared-platform-20261220/baseline/`. After: `tmp/category-cards/live/{new-products,reuse,tasks,donations}-{width}.png`. Controlled coverage: `tmp/category-cards/{trove,reuse,forge,haven}-{width}.png`, results.json. Live geometry-results.json retains completed cases even if navigation fails. TROVE1440 and HAVEN390 were visually inspected: aligned outline tiles, natural labels, genuine numerical totals and explicit unavailable counts, consistent theme.

Count availability is a dependency, not a decorative override. Some live count requests failed; no values were fabricated or changed to zero. Full site authenticated acceptance, pending lifecycle integrity/migration review and the wider BE-SHR-04/05 completion remain governed by the existing checkpoint; these category tests do not certify them. No full production build is claimed for this category-only pass.
