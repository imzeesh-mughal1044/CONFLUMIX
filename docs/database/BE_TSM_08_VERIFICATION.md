# BE-TSM-08 - FORGE analytics and performance insights

2026-12-11. Source implementation and automated tests are present. Authenticated browser/API acceptance, hosted execution deployment and profile-skill availability remain pending. This is not a production analytics sign-off.

## Requirements and page mapping

Inspected private SRS 8.14 and Blueprint DS-04/BE-TSM-08 plus Data Science Enhancement B.1–B.5. The enhancement report explicitly assigns TSM-02, TSM-07, TSM-08, TSM-09 and DS-04; TSM-11/12 have no separate chart specification. Execution/completion records supply lifecycle analyses rather than an invented TSM-12 dashboard. No automated selection/ranking/predictive model is added.

| Page | Actual integration |
| --- | --- |
| TSM-02 `/tasks/browse` | Existing filtered read and discovery_summary calculation preserved; restored missing FastAPI `/forge/discovery-summary` registration. |
| TSM-07 `/dashboard/tasks/posted` | Existing publisher response contract, four charts and `publisher.py` retained. Assignment actions link to the persisted workroom. Shared series renderer now supports single-series graphs without inventing an orange completed series. |
| TSM-08 `/dashboard/tasks/proposals` | `ProposalAnalyticsPanel`; protected `/api/tasks/analytics/proposals`; status/activity charts, decision/pending rates, comparable compensation summaries and box plots. Status summary cards now use complete scoped SQL counts, not a filtered/paginated page's counts. |
| TSM-09 `/dashboard/tasks/posted/[taskId]/proposals` | Same analytical module with taskId; server independently verifies publisher ownership. Descriptive comparisons remain separate from manual selection. |
| DS-04 `/insights/tasks` | Route delegates to `task-marketplace-analytics.tsx`; protected `/api/tasks/analytics/marketplace`; existing public shell/navigation/filter/chart classes retained. |
| TSM-12 history | Actual publication/proposal/assignment/submission/revision/completion events are retained as source records; no separate unsupported statistical module is asserted. |

New C# module: TaskAnalyticsEndpoints.cs. Typed web boundary: task-analytics-api.ts. Python: forge_insights.py, called through private FastAPI `/forge/insights` and `/forge/proposal-summary`. React renders existing series charts plus scoped box/scatter/density/heatmap components; no additional charting library is introduced. Existing TROVE routes remain registered and regression-tested.

## Sources and metric definitions

Marketplace SQL selects one row per publicly visible, actually published task from app.task, ref.category/ref.locality, task_skill/ref.skill, task_proposal, task_assignment and task_completion. Drafts and private lifecycle records are excluded. Category/skill/status/locality and UTC publication-date filters are parameterized. Extraction stops at 10,001 records and reports refinement required above 10,000; it never silently calculates only the first page. No proposal contents or participant identity is sent to marketplace charts. Personal proposals are solver-scoped, or publisher-scoped for a verified task ID.

Python removes duplicate IDs, coerces numeric/date values, preserves missing values, excludes invalid/negative budgets and durations, keeps zero-proposal tasks and counts each requested skill once/task. Fixed/hourly and currencies are analyzed separately. Calculations are dynamic; no dashboard metrics or analytical results are stored in new tables.

- Receipt/completion/expiration rates: numerator is eligible cohort tasks with received proposals/completed status/expired status; denominator is eligible published cohort. Ongoing tasks remain in the denominator. Receipt counts historical submitted proposals including withdrawal, not only active proposals.
- Selection rate: cohort tasks with assignment divided by cohort tasks receiving proposals. Null when denominator is zero.
- Completion duration: recorded completed_at minus published_at, in days, for completed tasks with nonnegative valid timestamp pairs. It is not active work time.
- Solver acceptance/rejection: recorded accepted or rejected decisions only; selected/completed assignment evidence preserves acceptance. Pending and withdrawn are excluded from the decision denominator. Pending percentage uses all distinct submitted proposals.
- Numeric outputs: mean/median/min/max/range, population variance/standard deviation, quartiles/IQR, p10/p90, supported skewness, histograms, density estimates, category box plots, budget/proposal scatter, skill/category/status frequencies, category outcomes and multivariate skill/status/week crosstabs.
- Box plots require four comparable observations; smaller samples retain descriptive summaries and an insufficient-data frame. KDE requires at least three observations with nonzero variation. Correlations require three paired observations; constant/missing variables remain null. Completed-duration matrices exclude ongoing tasks. These are explicit implementation thresholds, not claimed word-for-word business rules.
- IQR outliers use Q1-1.5 IQR and Q3+1.5 IQR; outliers remain in the underlying data and statistics. Correlation does not imply causation. Multivariate displays over 10,000 cells require narrower filters instead of huge matrices.
- UTC publication-date filters define the task cohort. Proposal/completion activity uses each event's own timestamp; event weeks may be outside that publication range. Last-N-day ranges include today's UTC calendar date and N-1 preceding dates.

Hosted `app.user_skill` is absent, and no maintained normalized profile-skill source is established in this checkout. The skill-availability module explicitly reports unavailable; profile counts/ratios are null, never inferred from proposals or set to zero. Python supports a validated API-supplied availability dataset when that shared source is implemented. Skill-profile persistence is a shared dependency; do not claim full availability analysis complete.

## Actual verification

Manual acceptance defect reproduced/fixed: missing whitespace after a C# raw
SQL string produced ANDp.solver_user_id / WHEREt.published_at and PostgreSQL
42601. These protected queries were not exercised by earlier anonymous 401
smoke checks. The endpoint now uses complete parameterized SQL builders; the
READ ONLY integration test invokes those exact builders for solver/owner/
foreign scopes and filters, then verifies actual FastAPI output. Three solver
proposals and four public tasks passed at checkpoint. No schema change was needed.
Frontend analytics now has explicit responsive chart frames, session-ready loading,
retry/focus refresh, abort and runtime contract validation. Four-state React
markup checks pass; actual browser layout and authenticated rendered acceptance
remain separate. See the latest manual acceptance section of the delivery report.

- Post-migration real-data check: SQL-scoped persisted data sent to the running
  private FastAPI matched SQL expectations: cohort=4, mean proposals=0.5, solver
  submitted=2, decided/accepted=1, acceptance=100%, task completion=0%; profile-skill
  availability stayed unavailable. API database health and discovery analytics
  returned 200, and the cumulative public/anonymous API matrix passed. This does
  not certify authenticated analytics gateway scoping or rendered charts.
- FORGE migrations `20261211084837` and `20261211084847` are now deployed and
  verified. The separate browser tool still fails with missing sandboxPolicy
  metadata before opening any page. The existing 26 Python tests and successful
  final-source production build remain valid; no analytics/frontend source change
  required another production build for this migration deployment.

- Final disk-efficient production verification (2026-12-11): isolated export
  `npm.cmd run build` exited 0, including TypeScript and 75 static pages. Only
  disposable webpack caching was disabled in the exported config; repository
  config and application source were unchanged. Started with 3.57 GiB free;
  generated output was about 19.29 MiB. Production HTTP checks passed for public
  FORGE landing/browse/existing detail/insights, TROVE, RELAY, HAVEN and login,
  and the four referenced FORGE CSS assets. Temporary server/output cleaned up.
  This supersedes the earlier disk-space build blocker, but does not establish
  rendered CSS correctness or authenticated lifecycle acceptance. The final
  analytics suite has 26 passing tests (the 24-test entry below is historical).

- Initial publisher/proposal lifecycle baseline and frontend typecheck passed.
- Restored the missing discovery router; full Python suite passed 24 tests, including empty/null rates, duplicate removal, budget-basis separation, invalid duration exclusion, completed acceptance preservation, retained outliers and preserved FORGE/TROVE routes. Two upstream deprecation warnings remain.
- C# API builds passed with zero warnings/errors; new execution rule matrix passed; frontend typecheck and targeted lint passed. Full lint had zero errors and four existing warnings (login diagnostic, donations ref cleanup, seller dashboard variable, listing-management variable).
- Temporary API and FastAPI returned expected 200/401 for the cumulative read-only smoke matrix. `/api/tasks/discovery/analytics` returned real sampleSize=4 on the later successful check. One intervening request failed because the Supabase transport was forcibly closed (SocketException 10054); a later health and analytics retry succeeded. Transient Npgsql errors now have a safe 503 response; no mutation is automatically retried.
- Public FORGE landing/browse/existing detail, insights, TROVE and RELAY page responses were 200. These HTTP responses are not visual or authenticated workflow acceptance.
- Browser automation could not initialize in the available session. No chart screenshot/responsiveness or three-account acceptance is claimed.

Final candidate/export build results and service cleanup are recorded in workflow.md. Shared notification retrieval remains pending; missing reference types/migration history are documented separately. No hosted analytics dataset, fake task/transaction, migration or Storage policy was inserted/changed to make charts appear populated.

## Integration and acceptance handoff

Preserve Program.cs's existing mappers/middleware plus MapTaskExecutionEndpoints, MapTaskAnalyticsEndpoints and named forge rate policy. Preserve existing publisher/discovery and all TROVE FastAPI routes plus the two new analytical routes. Retain globals/public/forge stylesheet imports; do not overwrite shared authentication or layout files. Deploy only reviewed, history-checked migrations using approved maintainer access; current restricted history/storage queries return 42501.

After deployment/API restart: authenticate publisher/solver; compare their proposal statistics against authorized SQL, verify filter-independent status counts, decision denominators and completed acceptance; compare marketplace charts against filtered published SQL; verify no private draft/foreign proposal is exposed; test empty dataset, zero observations, invalid dates, single/constant budgets, service stopped and 401/403 separately; confirm all chart frames/units and mobile layouts in a real browser. Repeat after the actual PR merge on actual merged main. No post-merge verification is claimed now.


## FORGE Skill & Opportunity Intelligence — Prompt04 (25 December 2026)

Prompt04 extends the existing implemented FORGE statistical engine into dedicated Publisher Audience & Engagement and Solver Opportunity/Personal sections. The earlier BE-TSM-08 passages remain historical evidence; new adapter uses stricter20-pair correlation/compatible cohorts while preserving old report contracts. Actual hosted columns, lifecycle checks, indexes, default ACLs/Storage policies/history inspected over restored Supabase MCP; shared migration20261224172243 confirmed. No DDL/migration/grant change. [New methods, page IDs and source](../data-science/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE.md); [new executed verification](../testing/FORGE_SKILL_AND_OPPORTUNITY_INTELLIGENCE_VERIFICATION.md).
