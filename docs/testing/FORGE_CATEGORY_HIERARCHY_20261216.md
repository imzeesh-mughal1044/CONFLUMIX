# FORGE dependent category dropdowns ? 16 December 2026

This refinement supersedes the single grouped picker described in [the earlier correction](FORGE_CATEGORY_SEARCH_20261216.md). No taxonomy, schema, migration or production API change.

## Exact verified inventory

Read-only hosted `ref.category` inspection and live `GET /api/tasks/categories` agree: **50 active records = six parent groups + 40 specific task categories + four standalone legacy categories**. The 40 leaf slugs exactly equal the existing 40 authored field-definition slugs. There are no missing authored categories and no new task taxonomy. The former 50 count counted parent and standalone rows alongside task categories.

| Existing parent group | Task categories | Exact task-category names |
|---|---:|---|
| Software & Development | 12 | Web Development; Mobile App Development; Software Development; Programming & Coding; Bug Fixing & Debugging; UI/UX Design; Database Management; API Integration; Website Testing & Quality Assurance; Technical Support & Troubleshooting; Computer Networking Tasks; Cybersecurity Consultation |
| Design & Multimedia | 8 | Graphic Design; Logo & Branding Design; Video Editing; Photo Editing; 3D Modeling & Rendering; Animation & Motion Graphics; Audio Editing & Sound Design; Presentation & PowerPoint Design |
| Writing, Language & Documents | 6 | Content Writing; Copywriting; Proofreading & Editing; Translation & Transcription; Document Formatting; Research |
| Data & Analytics | 6 | Data Entry; Data Visualization; Excel & Spreadsheet Tasks; Data Cleaning; Machine Learning & AI Tasks; Data Analysis |
| Marketing & Online Business | 5 | Digital Marketing; Social Media Management; SEO (Search Engine Optimization); E-commerce Support; WordPress & CMS Management |
| Administrative & Educational Tasks | 3 | Virtual Assistance; Email & Calendar Management; Academic & Educational Support |

Standalone active records, with no parent and no children: **Design** (`design`), **Writing** (`writing`), **Programming** (`programming`), **Office and Digital Support** (`office-digital-support`). These four rows are retained. Existing Research and Data Analysis rows are among the 40 children, not additional duplicates.

The complete IDs, slugs, parent IDs, sort orders and names are retained in [the read-only inventory snapshot](FORGE_CATEGORY_INVENTORY_20261216.json). No deletion, deactivation, reassignment, seed or other database write was performed.

## Behavior and changed files

- `apps/web/src/lib/forge-category-search.ts`: adds hierarchy helpers based solely on returned parentId relationships. Existing token/name/group matcher reused; no fixed group names/slugs in production logic.
- `apps/web/src/components/tasks/task-category-picker.tsx`: two labelled native dropdowns, **Category** and **Task category**. Each has an accessible search control; all choices remain browsable without entering search text. The operating system supplies scrolling, mouse, Tab/arrows/typeahead/Enter behavior. ArrowDown/Enter from a search moves focus to its paired dropdown without submitting the form. Category contains only parent records with children; Task category contains only children of the chosen parent. Task search and selection remain disabled until a parent is chosen. Search preserves current values, clear restores available options for that level, and loading/error/retry/no-match states remain distinct. Existing classes and responsive two-column-to-one-column CSS are reused.
- `apps/web/src/components/tasks/task-authoring-form.tsx`: tracks a transient group choice; saved leaf slug plus API parentId restores both dropdowns without another persisted field. A real group change clears the incompatible task selection. If category-specific details are present, the existing confirmation is shown first; cancel preserves everything, confirm clears the old leaf and attributes atomically with the new group. Re-selecting the current group is a no-op. UUID submission, field definitions, validation, preview, draft saving, publication, editing, compensation, attachments, profiles and notification integration remain on their existing paths.
- `apps/web/src/components/tasks/forge-profile-page.tsx`: six backend-driven parent fieldsets with child checkbox lists; shared search matches both names and group labels. Users retain multiple UUID selections across groups. Searching or hiding a choice never deselects it. Previously saved standalone or parent-only declarations appear separately as Other saved category selections, and are retained unless explicitly removed. No invented parent mapping or silent data conversion.
- `tests/frontend/forge-category-search.cjs`: updated inventory/hierarchy, real form callback and Solver multi-selection coverage; existing edit-restoration/search tests retained.

Compatibility: older tasks whose saved category is a standalone or parent-only record display their exact saved choice in a notice. It remains unchanged unless the publisher intentionally selects a replacement. New Task category dropdown choices are the 40 children; standalone/group-only rows are not misrepresented as children. Existing solver selections outside the leaf hierarchy remain visible/removable. The UI does not invent a new custom category or force a database cleanup. The original custom field definitions are retained for previously restored browser drafts, but there is no made-up custom option under an unrelated parent.

## Fresh verification

- Live category suite: PASS, six groups/40 children/four standalone and exact 40 authored-slug set equality; case/partial/group/whitespace queries, C#/C++ distinction, clearing, two dropdowns, initial task-disable, parent-specific children, selection preservation and keyboard focus. Actual form callbacks tested for edit-derived parent, group reset, confirmation/cancel, and clearing old category attributes on confirmation. Actual Solver rendering/callbacks tested for six group headings, cross-group multiple selection and preservation of saved standalone declarations. All 50 real category slugs plus one synthetic API-only UI fixture restore through the persisted-to-editor adapter.
- Frontend typecheck: PASS.
- Targeted installed ESLint on four changed frontend files: PASS, no diagnostics.
- Existing `forge-role-navigation`, `forge-studio-ui`, `forge-pricing-regressions`, `forge-pending-ds`, `forge-acceptance-regressions`, `forge-notification-integration`, `forge-css-recovery`: PASS. These retain pricing, role/session, Studio, 41 Data Science render contracts, 84 workroom permission cases, 360 navbar cases, feedback/download and 21 notification-store contracts. Do not sum overlapping assertions as a fabricated total.
- Existing responsive CSS inspected: task-category-picker uses two columns with the existing one-column mobile breakpoint; profile fieldsets and native controls retain existing styling. No stylesheet or design-system replacement.
- API `/health/db` and web `/tasks`: 200. Original real-writer rollback tests from the earlier correction passed draft/publish/edit UUID/field preservation and foreign-owner exclusion; they were not rerun because production backend persistence is unchanged. This refinement made read-only reference queries only.

## Traceability and limits

BE-TSM-01 / TSM-04?05 authoring/editing and Solver profile `/dashboard/tasks/solver/profile` use the same normalized backend IDs. Existing Data Science checklist/DS-04 category and skill declarations remain intact; parent UI choices are not counted as new demand or skill evidence. No new analytics computation, chart or API extraction is introduced. Seven existing relevant regression suites protect completed flows. Additional authoritative numeric Solver-profile page-ID mapping remains unavailable in checked-in references.

Tests use controlled React callbacks and markup, not signed-in browser automation. The preceding browser connection attempt failed with missing sandboxPolicy; native popup scrolling, actual OS keyboard behavior and signed-in responsive visual acceptance remain manual. This refinement does not relabel those as passed. No genuine task/profile was changed for testing. No production build rerun is claimed.

Manual acceptance:
1. At http://localhost:3000/tasks/new as a completed publisher, Category should offer six groups; Task category is initially disabled. Browse the native dropdowns by mouse/scroll or keyboard; select Software & Development and confirm its 12 children include Software Development.
2. Search each level independently with mixed case/partial text; clear to restore all options for that level. ArrowDown or Enter from search focuses the corresponding selector, and Enter does not publish the form. Check unmatched, loading and API-error/retry states.
3. Choose a task category and enter specialized attributes. Change Category: cancel preserves old selections/fields; confirm clears the old task category and attributes. Select a valid new child, preview and save an intended draft. Reopen its real `/tasks/{taskId}/edit` link and confirm both parent and child restore with attributes. Existing saved standalone records show the compatibility notice rather than an invented parent.
4. At http://localhost:3000/dashboard/tasks/solver/profile, verify headings/children, select categories from different groups with mouse or Space, search/clear and confirm selections remain. Save only intended changes. Existing legacy declarations stay visible until deliberately removed.
5. Repeat at 390px, 768px and desktop: no overflow, correctly labelled controls, normal Tab focus, native dropdown scrolling and unchanged Studio/nav/bell behavior.

Services reused without starts/stops/restarts: web port3000 PID8384 and API port5000 PID13316, healthy; analytics port8000 has no listener and is not needed for this UI change. No temporary service, migration, Git write, payment, unrelated marketplace or credential change.


### Dropdown-only presentation ? 16 December 2026

At the lead's request, removed the separate search inputs above Category and Task category. Each labelled field now contains one native dropdown in the former search-box position. Parent/child dependency, saved edit restoration, attribute-change confirmation and Solver hierarchy remain intact. Native keyboard typeahead and scrolling remain available; the earlier separate search controls are superseded. Expanded category regression and frontend typecheck pass.
