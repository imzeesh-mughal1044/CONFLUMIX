# CONFLUMIX Analytics Service (services/analytics)

> **Local startup correction, 26 December 2026:** From the repository root use `npm.cmd run dev` for all services, or `npm.cmd run dev:analytics` when only Python is absent. The canonical launcher loads the existing API private key without printing/writing it, refuses duplicate listeners and restarts unexpected worker exits. Direct bare uvicorn commands below require equivalent private configuration and do not provide supervision. Preserve healthy existing services. [Setup](../../docs/DEVELOPMENT.md), [actual reliability verification](../../docs/testing/ANALYTICS_RELIABILITY_20261226.md).

> **Academic deployment update, 21 December 2026:** Render Free cannot receive private-network traffic. Preparation now supports a public HTTPS transport protected by `ANALYTICS_API_KEY`, shared only with the ASP.NET gateway (`Analytics__ApiKey`). The production container requires a key of at least 32 characters; all routes except `/health` require it, including docs. No browser CORS, database credentials or direct website requests are added. This supersedes earlier network-private-only deployment wording for this temporary authenticated topology. See [the final guide](../../docs/deployment/FINAL_DEPLOYMENT_GUIDE.md) and [executed checks](../../docs/deployment/PREPARATION_CHECKS.md).

## FORGE analytical routes (2026-12-11 candidate)

`POST /forge/publisher-summary` retains the existing owner-scoped task contract. `POST /forge/discovery-summary` restores the existing filtered-public calculation route. New `/forge/insights` accepts `{tasks,availability:null|[...]}` and `/forge/proposal-summary` accepts `{proposals}` from the authenticated C# gateway. Inputs are capped at 10,000 rows for the new routes. Python has no database credentials and performs no operational writes. Bind to loopback locally and keep the service private in deployment; website clients use ASP.NET.

`src/forge_insights.py` calculates comparable-currency/basis summaries, histograms/KDE, quantiles/box data/outliers, actual UTC activity, skills/category distributions and correlation/crosstab matrices. Missing profile availability and insufficient/constant pairs stay unavailable; no fabricated observations, predictive forecasting or worker scoring is used. Completion duration is publication-to-recorded-completion days for valid completed records. Details and denominators: [BE-TSM-08](../../docs/database/BE_TSM_08_VERIFICATION.md). All existing TROVE routes/modules remain registered.

## Status

This service now includes the first reusable descriptive analytics slice for
TROVE browse and product-detail evidence. Operational records are selected and
authorized by the ASP.NET Core API; Python receives only the fields required
for calculations and does not write marketplace data.

Implemented endpoints:

- `POST /v1/trove/browse-analysis` — validated price statistics, availability,
  category frequency, quartiles and server-rendered PNG charts.
- `POST /v1/trove/product-analysis` — valid rating frequency/percentages,
  mean/median, listing completeness and supported return-reason frequency.
- `POST /v1/trove/seller-dashboard-analysis` — seller dashboard KPIs,
  descriptive statistics, weekly/category/status aggregates, data-quality
  metadata and four server-rendered analytical charts.

Empty or insufficient datasets return explicit availability states rather than
`NaN`, infinity or fabricated values.

## Prerequisites

### Pillow-independent rendering — 1 January 2027

Production and the five isolated academic demonstration scripts use Pygal 3.1.3
for chart layout and resvg-py 0.6.0 for PNG rasterization. Neither dependency
requires Pillow, Matplotlib, Seaborn, Cairo, Chrome or a host font installation.
The existing `data:image/png;base64,` fields, empty states and frontend consumers
are preserved. Pandas/NumPy calculations and cache authorization are unchanged.
SVG is an internal intermediate, never an endpoint input or response. Labels
are escaped and tooltip scripts are removed from the generated SVG tree.

`src/charts.py` implements the seven production figures: browse price histogram
and category availability; product rating distribution; seller weekly recorded
completed-order value, order-status donut, completed quantity by category and
order-value histogram. NumPy supplies the original equal-width histogram bins.
`src/academic_charts.py` preserves combined fixture exports, annotated skill
co-occurrence and NumPy linear-quartile/observed 1.5-IQR box plots; Pygal's default
quartile convention must not replace those definitions.

Both supported manifests inherit the same secure renderer; no vulnerable optional
visualization group is retained. CI audits runtime requirements, development
requirements and the installed environment. Use a fresh environment when moving
from the old manifests: installing a new manifest does not remove obsolete
Matplotlib/Seaborn/Pillow packages. The local maintenance performed for this change
also removed those three obsolete packages after baseline comparison.

The bundled `src/fonts/DejaVuSans.ttf` retains the prior renderer's font and its
redistribution notice in `src/fonts/LICENSE_DEJAVU`. It was copied unchanged from
the previously installed official Matplotlib distribution, SHA-256
`3fdf69cabf06049ea70a00b5919340e2ce1e6d02b0cc3c4b44fb6801bd1e0d22`.
Docker already copies this directory with `src/`; no OS packages are required.
Python 3.13 Linux execution remains a GitHub/hosting verification boundary;
Windows tests and official Linux wheel resolution do not prove Linux execution.

Reconciliation, chart inventory, tests and outstanding release gates are recorded
in the existing [acceptance handover](../../docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md).

- Python 3.11 or newer (Python 3.14 was used when the manifest was pinned).
- No database or WSL installation is required to run the scaffold.

## Windows PowerShell setup

Reuse the service virtual environment, creating it only if absent. Run its
Python directly so activation and execution-policy changes are unnecessary:

```powershell
cd services/analytics
if (!(Test-Path .venv/Scripts/python.exe)) { python -m venv .venv }
.venv/Scripts/python.exe -m pip install -r requirements-dev.txt
.venv/Scripts/python.exe -m pip check
```

For runtime-only installations use `requirements.txt`. Re-run the manifest
installation after repository updates; satisfied versions remain installed.
Do not upgrade packages independently of the approved manifests.

Start the service:

```powershell
.venv/Scripts/python.exe -m uvicorn src.main:app --reload --host 127.0.0.1 --port 8000
```

Verify:

```powershell
Invoke-RestMethod http://127.0.0.1:8000/health
```

## macOS / Linux (including WSL)

```bash
cd services/analytics
python3 -m venv .venv
source .venv/bin/activate
python -m pip install --upgrade pip
python -m pip install -r requirements.txt
python -m uvicorn src.main:app --reload --host 127.0.0.1 --port 8000
```

## Tests

```powershell
.venv/Scripts/python.exe -m pip install -r requirements-dev.txt
.venv/Scripts/python.exe -m pytest
```

## Configuration

Set environment variables directly, or use your process manager. The service
does not require secrets for the scaffold. See [`.env.example`](.env.example)
for the planned variables. Any database URL is server-side only and must never
be exposed to the browser.

## Reproducibility

- Runtime dependencies are pinned in [`requirements.txt`](requirements.txt).
- Development/test dependencies are pinned in
  [`requirements-dev.txt`](requirements-dev.txt).
- The virtual environment (`.venv/`) is ignored by Git.

From the repository root, start the three configured services with
`$env:ASPNETCORE_ENVIRONMENT='Development'; npm.cmd run dev` after checking that
ports 3000, 5000 and 8000 are free. The root script already uses this virtual
environment. Existing API User Secrets and frontend local configuration remain
required; see [development setup](../../docs/DEVELOPMENT.md).

Verified 2026-12-11: Python 3.13.7; all pinned runtime/test libraries imported,
`pip check` passed, and 26 analytics tests passed. No package versions changed.
The configured test API on port 5106 returned HTTP 200 for database health and
discovery analytics through FastAPI on port 8000. Authenticated new analytical
cohorts still require publisher/solver acceptance testing.
