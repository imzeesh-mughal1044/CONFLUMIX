# CONFLUMIX Analytics Service (services/analytics)

## Status

BE-TSM-03 also adds `POST /forge/discovery-summary`. The ASP.NET discovery API supplies only public, filtered task records. Pandas/NumPy calculate budget statistics grouped by currency and budget type plus skill/category frequencies. This endpoint does not extract database records and must remain on private/loopback infrastructure. See `docs/database/BE_TSM_03_VERIFICATION.md` at the repository root for filter semantics and verification.

TSM-07 now supports `POST /forge/publisher-summary`. ASP.NET retrieves owner-scoped PostgreSQL records and sends them server-to-server. Run this service on loopback/private infrastructure, configure API `Analytics:BaseUrl`, and expose publisher analytics only through the authenticated ASP.NET endpoint. No database credentials or browser access are required by this calculation endpoint.

The service exposes health endpoints and the approved FORGE publisher and
discovery descriptive calculations. ASP.NET supplies authorized datasets;
the service does not extract database records directly. Other marketplace
analytics and academic plotting remain separate work.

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
