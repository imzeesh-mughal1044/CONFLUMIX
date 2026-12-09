# CONFLUMIX Analytics Service (services/analytics)

## Status

This service now includes the first reusable descriptive analytics slice for
TROVE browse and product-detail evidence. Operational records are selected and
authorized by the ASP.NET Core API; Python receives only the fields required
for calculations and does not write marketplace data.

Implemented endpoints:

- `POST /v1/trove/browse-analysis` — validated price statistics, availability,
  category frequency, quartiles and Matplotlib charts.
- `POST /v1/trove/product-analysis` — valid rating frequency/percentages,
  mean/median, listing completeness and supported return-reason frequency.
- `POST /v1/trove/seller-dashboard-analysis` — seller dashboard KPIs,
  descriptive statistics, weekly/category/status aggregates, data-quality
  metadata and four server-rendered analytical charts.

Empty or insufficient datasets return explicit availability states rather than
`NaN`, infinity or fabricated values.

## Prerequisites

- Python 3.11 or newer (Python 3.14 was used when the manifest was pinned).
- No database or WSL installation is required to run the scaffold.

## Windows PowerShell setup

Create and activate a local virtual environment so the project never depends on
a globally installed Python:

```powershell
cd services/analytics
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install --upgrade pip
python -m pip install -r requirements.txt
```

If PowerShell blocks activation, run this once for the current user:

```powershell
Set-ExecutionPolicy -Scope CurrentUser -ExecutionPolicy RemoteSigned
```

Start the service:

```powershell
python -m uvicorn src.main:app --reload --host 127.0.0.1 --port 8000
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
python -m pip install -r requirements-dev.txt
python -m pytest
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
