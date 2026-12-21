# HAVEN need authoring and discovery UI - 2026-12-20

## Scope

Refined `/donations/needs/new`, `/dashboard/donations/needs`, `/donations/needs` and `/donations/needs/d7a62cb0-b53b-4d86-9a21-8978d7135cf6` using the existing UX brief and UI/UX Pro Max guidance. Existing Organization Studio, marketplace navigation and chart types remain in place.

## Behavior and files

- `apps/web/src/components/donations/haven-need-form.tsx`: files can be selected, previewed and removed immediately. Selecting files creates no server record. Publish calls the existing save contract with `publish: true` directly; Save draft is an explicit secondary option. Optional private uploads follow the successful save. A partial upload failure retains the saved ID/version and remaining files; retry updates that same need. File count, size and MIME checks complement the existing server signature/ownership checks.
- `apps/web/src/services/haven-needs.ts`: supporting document metadata now reflects the actual need-document response, which has no organization-document `kind` field. Existing URLs and API operations are unchanged.
- `apps/web/src/components/donations/haven-needs.tsx`: scoped discovery/header classes and clear public card detail links; existing filters, pagination, ownership and analytical requests remain in place.
- `apps/web/src/components/donations/haven-need-polish.css`: page-scoped form, picker, queued-document, discovery/card, chart-container, legend and table spacing. Tables retain keyboard-accessible horizontal scrolling where necessary.

No API, SQL, migration, payment, permission, storage policy or analytical calculation changes. Genuine records were not created or edited. No Git operations were performed.

## Verification

- Frontend typecheck: passed after fixing duplicate document-picker `aria-describedby` attributes.
- Frontend lint: passed.
- Browser: all four routes captured at 1920, 1440, 1024, 768 and 390 pixels; no document-level horizontal overflow. Focused chart and document captures reviewed at desktop, tablet and mobile sizes. Final pager alignment checks passed at 1440 and 390 pixels. Edited source whitespace/conflict-marker scan passed without Git operations.
- All six dashboard chart SVGs and the public detail chart SVG are byte-identical before/after. Bar/line shapes, axes, series, colors, values and calculations remain unchanged; only surrounding presentation changed.
- Public discovery/detail used real read-only API data. Owner authoring/dashboard used the approved test-account authentication with explicitly controlled organization/analytics responses. Every owner write was intercepted; this is browser contract coverage, not live owner persistence acceptance. The available test account does not own the requested genuine organization.
- Controlled browser interaction checks: 20 passed, including file selection/removal with zero writes, invalid type/empty/oversize/count rejection, direct publication, partial upload recovery to the same ID/version, explicit draft saving, server validation preservation, blob image preview, optional documents and synchronous repeated-submit protection.
- Python need analytics regression: 18 passed (`tests/test_haven_needs.py`). Pytest emitted a non-failing cache-write permission warning; calculations and tests completed successfully.
- Isolated frontend production build: passed, including the final mobile pager CSS (119 static pages generated; exit 0). The final CSS selector is present in production assets, and all four edited source files match the isolated build snapshot. The user's running development server and its `.next` output are preserved.

Local evidence is in ignored `.tmp/haven-needs-polish/`: before/after screenshots, focused captures, chart signatures/comparison, interaction results and command logs. Build source is isolated under `.tmp/haven-needs-build/` with existing dependencies reused.

## Services and limitations

Existing web/API services were reused. After the interrupted session analytics port 8000 was absent, so the approved existing analytics service was started; no duplicate was started. Final probes on 2026-12-20 10:07 PKT: web3000 PID16232, API5000 PID1472 and analytics8000 PID15296 all HTTP200. The real requested progress endpoint also returned HTTP200. Services remain available for manual acceptance.

Actual organization-owner create/upload persistence was deliberately not exercised against genuine records. Server authorization and private document storage continue to use their existing implementation.
