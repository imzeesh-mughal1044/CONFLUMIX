# CONFLUMIX

**The Multi-Mode Marketplace for Local Exchange.**

## Overview

CONFLUMIX is a unified multi-mode marketplace developed by a team of four third-semester BS Data Science students. It is being built to meet academic requirements across Software Engineering, Data Structures and Algorithms (C#), Introduction to Data Science (Python), and Computer Networks.

The platform integrates four distinct branded marketplaces under a single, shared infrastructure:

1. **TROVE** — New Product Marketplace. *Discover Products Worth Having.*
2. **RELAY** — Pre-Owned Marketplace. *Give Products Another Life.*
3. **FORGE** — Task & Skill Marketplace. *Turn Skills Into Solutions.*
4. **HAVEN** — Donation & Social Impact Marketplace. *Connecting Resources With Real Needs.*

The functional module identities and existing technical identifiers remain unchanged. CONFLUMIX is the parent platform: **one platform, multiple forms of value exchange, one shared data ecosystem.**

## Technology Stack

- **Frontend:** Next.js, React, TypeScript, Tailwind CSS
- **Backend:** C#, ASP.NET Core Web API
- **Database & Authentication:** Supabase PostgreSQL and Supabase Auth
- **Analytics Service:** Python, FastAPI, Pandas, NumPy, Matplotlib, Seaborn
- **Version Control & Collaboration:** Git and GitHub
- **Frontend Deployment:** Vercel
- **Backend & Analytics Deployment:** To be decided later

## Project Structure

See [docs/structure.md](docs/structure.md) for a detailed explanation of the repository organization, directory responsibilities, and planned architectural boundaries.

## Documentation

- [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md) – Windows PowerShell setup and portability rules.
- [docs/structure.md](docs/structure.md) – Repository structure and directory responsibilities.
- [docs/requirements/PRD.md](docs/requirements/PRD.md) – Product Requirements Document.
- [docs/TRD.md](docs/TRD.md) – Technical Requirements Document (draft).
- [docs/UI/UX_brief.md](docs/UI/UX_brief.md) – UI/UX design system brief.
- [docs/database/](docs/database/) – Database design draft, schema and migration plan.
- [supabase/README.md](supabase/README.md) – Optional Supabase CLI and migrations workflow.
- [CONTEXT.md](CONTEXT.md) – Project context and implementation inventory.
- [workflow.md](workflow.md) – Chronological implementation record.
- [AGENTS.md](AGENTS.md) – Guidelines for AI coding agents.

## Local development

The repository is portable: WSL is an optional development tool, **not a runtime requirement**. Windows PowerShell is a supported environment for all services, and the team uses hosted Supabase as the shared database.

Quick start from Windows PowerShell:

```powershell
# Frontend
cd apps/web
npm install
Copy-Item .env.example .env.local   # then add your own public Supabase values
npm run dev

# API (separate terminal)
cd apps/api
dotnet restore
dotnet run

# Analytics (separate terminal)
cd services/analytics
python -m venv .venv
.\.venv\Scripts\Activate.ps1
python -m pip install -r requirements.txt
python -m uvicorn src.main:app --reload --host 127.0.0.1 --port 8000
```

Full instructions, environment-variable ownership, and optional Supabase CLI setup are in [docs/DEVELOPMENT.md](docs/DEVELOPMENT.md).

## Current Development Status

The Next.js frontend is implemented as a substantial browser-local prototype with Supabase SSR authentication. The ASP.NET Core API and Python analytics service are currently minimal portability scaffolds (health/identity endpoints only); domain endpoints, database access, JWT validation, and descriptive analysis remain planned work. Database design documents and a proposed migration plan exist under `docs/database/`, but no migration has been applied to the shared project. No CI workflow is configured yet.
