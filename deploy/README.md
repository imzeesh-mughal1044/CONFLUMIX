# Academic deployment preparation — 21 December 2026

Prepared configuration, **not a deployment or a zero-cost guarantee**. No service, plan,
Git integration or remote repository was changed. Containers have not been built in this session.
Use the repository root as Docker context; paths are portable and no demo directory is required.

The lead's direction remains Vercel Next.js, Render ASP.NET, hosted Supabase, and a separately
approved private Python service. The existing analytics README requires private deployment.
Do not silently publish its computational endpoints as an unauthenticated public free service.
An approved zero-cost private hosting/access arrangement is still required.

## Frontend

Vercel project root: `apps/web`; existing `npm run build`; normal Next.js framework preset.
Build-time variables: `NEXT_PUBLIC_SUPABASE_URL`, `NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY`,
`NEXT_PUBLIC_API_BASE_URL=https://<approved-api-host>`.
Never set `CONFLUMIX_VERIFY_BUILD` on the deployment: it selects an isolated local test output.
Do not put server Storage, database or Safepay credentials into `NEXT_PUBLIC_*`.

The installed Next.js launcher reports a known security advisory. Review and resolve the
affected dependency versions before deployment; no automatic upgrade was attempted here.

## API

Dockerfile: `deploy/api.Dockerfile`; health path `/health`; separately verify `/health/db`.
Render's `PORT` is consumed at runtime. Set secrets in the host dashboard, never in this file:

| Setting | Required value / boundary |
| --- | --- |
| `ConnectionStrings__Conflumix` | Existing restricted login and approved session pool endpoint; TLS; explicit Maximum Pool Size=4, Minimum Pool Size=0, idle expiry=30, Max Auto Prepare=0, reset enabled |
| `Database__MaxPoolSize` | 4 maximum per instance; coordinate shared budget before adding replicas |
| `Database__UseTransactionPool` | false; preserve the approved session topology |
| `SharedLifecycle__EnableTransitions` | false |
| `Cors__AllowedOrigins__0` | Exact deployed HTTPS frontend origin; add only approved additional origins |
| `Supabase__Url` | Existing approved project's HTTPS URL |
| `Supabase__PublishableKey` | Existing publishable key for owner-scoped uploads |
| `Supabase__SecretKey` | Existing server-only key for the private media proxy; never browser-visible |
| `Analytics__BaseUrl` | Approved reachable private analytical service URL; no deployed localhost fallback |
| `Safepay__ReturnBaseUrl` | Deployed frontend HTTPS origin; preserve Sandbox mode and existing key configuration |

Use the existing auth issuer/audience configuration and existing Sandbox/webhook configuration
from the approved API setup. Do not rotate, print or copy secrets into reports. Update Supabase
Auth Site URL and the exact deployed `/auth/callback` allowlist entry. Configure any provider
webhook with its final public API endpoint; the old temporary tunnel is not deployment configuration.
No new payment acceptance is implied, and unresolved monetary contributions remain unresolved.

Connection budget: sum of maxima for all API instances and other session clients, plus reserve,
must remain within the reported shared 15-session limit. Python receives authorized API exports
and has no database pool. Local smoke tests do not establish deployed TLS/network behavior.

## Persistent images and analytics

`product-media` stays private. Store object paths and media IDs; the API resolves them with its
server-only configuration. Never persist a signed URL as permanent identity. The external demo
folder contains source assets/manifests only. Neither container needs local source photographs.
`deploy/analytics.Dockerfile` preserves the separate Python process and uses one worker.
Temporary Matplotlib cache files are disposable; records and photographs remain in Supabase.

## Cost and acceptance gates

The [Render free-service documentation](https://render.com/docs/free) and
[Vercel Hobby documentation](https://vercel.com/docs/plans/hobby) were checked on 21 December 2026.
Free plans have usage and eligibility limits. Confirm the actual workspace quotas, service
availability, cold-start behavior and billing controls in the selected accounts. A successful
local build does not verify those accounts or promise free operation through 5 January 2027.
Cold-starting Python may exceed the current API analytical timeout; preserve the visible service
failure/retry state rather than interpreting it as zero observations.

Before separate lead-authorized deployment: resolve the security advisory, approve private
analytics hosting/access, confirm free quotas and the shared connection budget, build both
containers, set HTTPS origins/callbacks/secrets, then verify authenticated reads and private media
through the deployed origins. No automatic deployment configuration or paid plan was enabled.
