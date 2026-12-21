# HAVEN post-merge runtime recovery

The running services were older than the reconciled code. The old API returned404 for `/api/haven/impact`; the live Python OpenAPI document lacked `/v1/haven/impact-analysis` and `/v1/haven/forge-analysis`. Health200 alone had not established domain-route availability. The merge report explicitly noted that existing processes had not been reloaded.

Verified the exact task-owned API assembly and analytics process/parent before restarting only those services. Loaded the previously tested `tmp/merge-final-api/Conflumix.Api.dll` and current `src.main:app`. Frontend was preserved. No database changes, migrations, grants or Git writes. Lifecycle writes remain disabled in process configuration.

Actual checks after reload:

- API/database health HTTP200.
- Public persisted `/api/haven/impact` HTTP200; genuine receipt totals are currently zero, not fabricated populated charts.
- Organization fulfillment analytics and matching analytics return401 without credentials, preserving their authentication boundary. Genuine authenticated page rendering still requires user confirmation.
- Live Python lists impact, FORGE and matching analytical routes.
- Explicit empty-input impact contract HTTP200/empty; this controlled request is not populated authenticated acceptance.
- API PID11172 on5000, analytics listener PID6268 on8000 (launcher19300); frontend PID8292 on3000 preserved. Services remain available for manual acceptance.

Refresh the affected signed-in HAVEN page. If it still fails, obtain its exact route and alert; do not infer authenticated success from the public/contract checks above. Broader lifecycle mutation acceptance remains pending.
