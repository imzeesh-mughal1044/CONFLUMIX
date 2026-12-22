# Academic deployment configuration

The current authoritative instructions are [FINAL_DEPLOYMENT_GUIDE.md](../docs/deployment/FINAL_DEPLOYMENT_GUIDE.md), prepared 21 December 2026 for evaluation through 5 January 2027. This directory contains Dockerfiles, not a deployed environment.

- Vercel Hobby: Next.js root `apps/web`, Node 24.x, `npm ci`, `npm run build`.
- Render Free API: repository-root Docker context, `deploy/api.Dockerfile`, assigned `PORT`, `/health` and separate `/health/db` acceptance.
- Render Free analytics: repository-root Docker context, `deploy/analytics.Dockerfile`, assigned `PORT`, one Uvicorn worker, `/health`.
- Render Free cannot receive private-network traffic. The two-service academic topology uses public HTTPS with a shared server-only key (`Analytics__ApiKey` / `ANALYTICS_API_KEY`); all Python routes except health require the key. Do not deploy old unauthenticated Python source publicly.
- Existing Supabase only. Session5432, restricted login, TLS, reset-on-close, max4 per API. Lifecycle writes stay disabled. Python/Vercel have no database pool.
- No Docker image build, hosting change, migration, record change, Git write or payment is implied by these files. Verify current free quotas before deployment; two services share Render's 750 monthly running hours.

The guide contains exact command tables, environment value sources, OAuth/Sandbox callbacks, connection/hour budgets, exclusions, evidence and launch gates. Never put secrets in Docker build arguments, Git or frontend variables.
