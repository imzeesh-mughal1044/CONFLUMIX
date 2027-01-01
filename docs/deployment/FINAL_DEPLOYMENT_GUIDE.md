# CONFLUMIX — final academic deployment guide

Prepared **21 December 2026** for demonstration through **5 January 2027**. Preparation only: no deployment, Git write, migration, payment, plan change or demonstration-record mutation is authorized or performed here. Final hostnames are assigned by the lead's hosting accounts; placeholders below are not existing deployments.

## Deployable topology and immediate gates

Final documentation/working-tree check: **22 December 2026**. Builds, dependency audits and the bounded persisted-data verification below were executed on 21 December; they are not represented as new tests on 22 December. At final local inspection, ports3000/5000/8000 had no listeners; this preparation started or stopped no service.

Browser → Vercel Next.js → Render ASP.NET → existing Supabase. ASP.NET selects authorized records and calls a second Render FastAPI service over **HTTPS with a shared server-only key**. Python has no database, Supabase or payment credentials. Its `/health` is public; all other routes require `X-Conflumix-Analytics-Key` when configured. The production container refuses an absent/short key. There is no browser-to-Python integration or Python CORS policy.

Render Free cannot host private services or receive private-network traffic. Use **two Free Web Services**, not a paid Private Service. This preparation adds application authentication for the public analytics hostname; it does not make that hostname network-private. Earlier private-only guidance is superseded for this authenticated academic deployment. Never deploy the earlier unauthenticated Python source publicly.

Unresolved account gates: actual remaining free hours/build minutes/egress, Git integration eligibility, final hostnames, Google test-user access, existing Sandbox credentials/dashboard settings, and Linux container memory/build acceptance. Do not select a paid plan, paid private service, extra instance, persistent disk or paid database. Docker is not installed in this preparation environment; a successful .NET/Python source check is not a container-build claim.

## Exact service configuration

Use existing integrated `main`; the lead alone publishes these working-tree corrections. Do not run the root Windows `npm run dev` command on any host.

| Order / hosting service | Repository root directory | Runtime | Build / install command | Start command | Dockerfile | Port / health |
| --- | --- | --- | --- | --- | --- | --- |
| 0. Existing Supabase | Not deployed from repository | Existing hosted PostgreSQL, Auth, Storage | None; **no migration, seed, reimport or new database** | Managed by Supabase | None | Existing TLS session pool 5432; API `/health/db` verifies runtime connectivity |
| 1. Render `conflumix-analytics`, **Free Web Service** | Repository root, leave Root Directory empty | Docker, Python 3.13, one Uvicorn worker | Docker build from root; image runs `pip install --no-cache-dir -r requirements.txt` | Image CMD: `uvicorn src.main:app --host 0.0.0.0 --port ${PORT:-10000} --workers 1` | `deploy/analytics.Dockerfile` | Platform `PORT`, default 10000; `/health` |
| 2. Render `conflumix-api`, **Free Web Service** | Repository root, leave Root Directory empty | Docker, ASP.NET Core .NET 10, one instance | Docker multi-stage restore and `dotnet publish apps/api/Conflumix.Api.csproj -c Release --no-restore -o /publish /p:UseAppHost=false` | Image ENTRYPOINT: `dotnet Conflumix.Api.dll --urls http://0.0.0.0:${PORT:-10000}` | `deploy/api.Dockerfile` | Platform `PORT`, default 10000; `/health`; separately check `/health/db` |
| 3. Vercel frontend, **Hobby** | `apps/web` | Next.js 16, React 19, Node **24.x**, Next.js framework preset | Install `npm ci`; Build `npm run build`; output Next.js default, no custom directory | Vercel-managed Next runtime; local production equivalent `npm run start -- --hostname 0.0.0.0 --port $PORT` | None | Vercel manages port/TLS; `/` smoke check |

For Docker services leave Render dashboard Build Command / Docker Command overrides empty: use the Dockerfile. No external PowerShell startup file is needed. Render terminates HTTPS and forwards to the container's HTTP listener. Do not enable application HTTPS redirects to a nonexistent container TLS port. No forwarded-header-dependent callback generation is used by the current API; Safepay uses the explicit return origin.

Optional native Python alternative: Root Directory `services/analytics`, runtime Python 3.13, build `pip install -r requirements.txt`, start `uvicorn src.main:app --host 0.0.0.0 --port $PORT --workers 1`; set all analytics variables below. The Docker route pins the interpreter and is the reviewed default.

## Environment variables and value sources

Set secrets only in each provider's environment dashboard. A variable listed here is a **name**, never an instruction to paste its value into chat, Git, a screenshot or this guide. Rebuild Vercel after changing any `NEXT_PUBLIC_*` value.

### Vercel — Production environment

| Name | Value source / exact requirement |
| --- | --- |
| `NEXT_PUBLIC_API_BASE_URL` | Final Render API **HTTPS origin**, no trailing slash; from API dashboard after deployment |
| `NEXT_PUBLIC_SUPABASE_URL` | Existing project `ddjwwkhvtcmuwkjjukbk` Project Settings / Data API URL |
| `NEXT_PUBLIC_SUPABASE_PUBLISHABLE_KEY` | Existing project's **publishable** key; legacy anon key only if already approved. Never secret/service-role key |

Use Node 24.x in Vercel Project Settings. Never set `CONFLUMIX_VERIFY_BUILD` on Vercel. That flag selects a local isolated verification output. Do not upload `.env.local`. Production builds on Vercel reject absent or loopback public URLs. Browser API URLs are compiled into JavaScript; changing only a Render variable cannot repair an old frontend bundle.

### Render API

| Name | Value source / exact requirement |
| --- | --- |
| `ASPNETCORE_ENVIRONMENT` | Literal `Production` (also set by Dockerfile) |
| `ConnectionStrings__Conflumix` | Existing approved **restricted runtime login** from API User Secrets/lead's secure configuration, using the existing Supabase session pool host and port **5432**. Do not substitute `postgres`, owner, service-role or a dashboard administrator login |
| `Database__MaxPoolSize` | Literal `4` maximum per API instance; see budget below |
| `Database__UseTransactionPool` | Literal `false`; no silent switch to 6543 |
| `SharedLifecycle__EnableTransitions` | Literal `false` |
| `Cors__AllowedOrigins__0` | Exact final Vercel HTTPS origin, **without** path, wildcard or trailing slash; obtain from selected Vercel project domain. Additional explicit origins use `__1`, `__2` only when deliberately approved |
| `Supabase__Url` | Same existing project's HTTPS URL as frontend |
| `Supabase__PublishableKey` | Existing publishable key, used for owner-scoped Storage operations |
| `Supabase__SecretKey` | Existing server-only Supabase key already used by media delivery; from approved API configuration / project API keys. **API only**; no Vercel/Python copy |
| `Supabase__UseJwks` | Preserve existing approved value. Use `true` only if existing project JWTs use the configured asymmetric signing keys |
| `Supabase__JwtIssuer` | Existing project's exact issuer, normally `https://ddjwwkhvtcmuwkjjukbk.supabase.co/auth/v1`; use current approved API setting |
| `Supabase__JwtAudience` | Literal `authenticated` unless the existing approved API setting differs |
| `Supabase__JwtSecret` | **Only when existing `UseJwks=false`**: existing server JWT signing secret from secure API setup. Do not put an API key here, rotate keys, or change algorithm just for deployment |
| `Analytics__BaseUrl` | Final analytics **HTTPS public origin** from step 1 Render dashboard; no laptop/loopback/private Render hostname |
| `Analytics__ApiKey` | New random server-to-server secret, at least 32 characters, generated in a secure password manager; exact same value as analytics `ANALYTICS_API_KEY`. Never frontend-visible |
| `Analytics__TimeoutSeconds` | Keep `12` initially. Some domain routes retain explicit 5–15 second limits; raising this variable alone does not remove those limits |
| `Safepay__ReturnBaseUrl` | Exact final Vercel HTTPS origin, no trailing slash |
| `Safepay__ApiKey` | Existing **Sandbox** merchant API key from approved API configuration / Sandbox merchant dashboard |
| `Safepay__SecretKey` | Existing Sandbox merchant secret from the same secure source |
| `Safepay__WebhookSecret` | Existing Sandbox endpoint signing secret from secure configuration / provider endpoint settings |
| `PORT` | Assigned by Render; image consumes it. Do not copy local 5000 or Windows launch profiles |

For the connection string preserve `SSL Mode=Require` or an existing stronger certificate-verifying mode, `Maximum Pool Size=4;Minimum Pool Size=0;Connection Idle Lifetime=30;Max Auto Prepare=0;Multiplexing=false;No Reset On Close=false`. Preserve any existing stronger certificate settings and restricted username. No `Trust Server Certificate=true`, insecure TLS bypass, new grants or role expansion. Special characters in the password must stay correctly connection-string quoted; do not reconstruct the string with shell interpolation. Production startup validates topology, TLS, lifecycle, URLs and CORS and rejects unsafe/missing configuration.

Current Safepay adapter hardcodes Sandbox provider routing. There is no `Safepay__Environment` switch to invent. Missing provider credentials leave payment functionality unavailable; they must not be replaced by dummy keys to claim successful deployment.

### Render analytics

| Name | Value source / exact requirement |
| --- | --- |
| `CONFLUMIX_ENVIRONMENT` | Literal `production`; set in Dockerfile and must remain so |
| `ANALYTICS_API_KEY` | Same secure random value as API `Analytics__ApiKey`; keep only on these two servers |
| `PORT` | Render-assigned; consumed by Uvicorn startup |
| `MPLBACKEND` | `Agg`, Dockerfile default |
| `MPLCONFIGDIR` | `/tmp/conflumix-matplotlib`, Dockerfile default; disposable font/cache data only |
| `OMP_NUM_THREADS`, `OPENBLAS_NUM_THREADS`, `MKL_NUM_THREADS` | `1`, Dockerfile defaults, bounded numerical parallelism |
| `PYTHONUNBUFFERED`, `PYTHONDONTWRITEBYTECODE` | `1`, Dockerfile defaults |

No Supabase key, database URL, user password, JWT signing key or Safepay credential belongs on Python. Keep one worker on Free. Every analytical gateway call uses a dedicated named client that attaches the key and refuses HTTP redirects; media/payment clients do not receive that header. Existing loopback development without a configured key remains supported.

## Safe database connection budget

Previously observed shared session capacity: **15** (not freshly changed or guaranteed). Per-instance API maximum **4**; Python **0**; Vercel **0** database connections (it uses API/Auth HTTPS).

| Consumer | Maximum budget |
| --- | --- |
| Hosted API steady state | 4 |
| Temporary old+new API overlap during rollout | Additional 4 |
| One existing local developer API, if retained | 4 |
| Operational/diagnostic reserve | 3 |
| Worst planned concurrent total | **15** |

Steady hosted operation plus reserve is 7. Overlapping rollout plus one local API plus reserve reaches 15 exactly; no headroom for another API process or SQL tool. Prefer stopping the lead's own local API before a hosted rollout; never stop someone else's process. No auto-scaling or second steady instance. Confirm actual hosted pool capacity in Supabase before deployment and coordinate tools with the lead; if other clients exist, reduce runtime maxima deliberately rather than expanding hosted quotas. Background workers share the API datasource; they do not each receive a new four-connection allowance. Python receives selected JSON after gateway authorization.

## Supabase and Google dashboard changes — lead executes

1. Keep existing project, accounts, schemas, RLS, private buckets and stored object paths. **No migration or seed.** Verify project's current free-plan usage/status; do not enable a paid add-on. Maintain private `product-media`, profile/document and other existing private buckets.
2. Supabase Authentication → URL Configuration: set **Site URL** to the final Vercel HTTPS origin. Add the exact `https://<vercel-domain>/auth/callback` redirect entry; preserve intentional local development entries. The current OAuth code adds a safe `?next=...` query, so verify the chosen callback allowlist rule accepts that path/query using Supabase's documented matching. Prefer a stable Production domain, not every Preview URL or a broad wildcard.
3. Supabase Google provider: retain current enabled provider, existing Client ID and secret. Google Cloud → Google Auth Platform → Clients → existing Web Application: add the final Vercel origin under **Authorized JavaScript origins**. The **Authorized redirect URI is the Supabase callback** `https://ddjwwkhvtcmuwkjjukbk.supabase.co/auth/v1/callback`, not the Vercel `/auth/callback` route. Read the provider dashboard's displayed callback if a custom Auth domain is configured.
4. Google Audience: if the existing consent screen remains Testing, include evaluator Google accounts as existing OAuth test users; verify access before the evaluation. Keep only required `openid`, email and profile scopes. Never paste the Google client secret into Next.js environment variables. No custom domain, brand-verification purchase or scope expansion is required for preparation.
5. Confirm deployed frontend can refresh cookie sessions, complete `/auth/callback`, and call `/api/auth/me` with the real Supabase bearer token. API keeps issuer/audience/signature/expiry checks. No CORS wildcard or browser database access is needed.

## Safepay Sandbox dashboard changes — lead executes, no payment test

Set `Safepay__ReturnBaseUrl` to Vercel. Configure existing Sandbox webhook endpoint to `https://<api-domain>/api/payments/safepay/webhook`, with its matching signing secret and existing supported event subscriptions. Replace the expired local Quick Tunnel URL, not existing transaction records. CORS does not authorize provider webhooks; existing signature validation and server reporter verification remain required.

Current return/cancel routes: TROVE `/new-products/checkout/result/{orderId}`; professional RELAY `/reuse/checkout/result/{orderId}`; FORGE `/dashboard/tasks/work/{assignmentId}?verifyPayment=1#payment`; HAVEN `/account/donations/contributions?verifyPayment={contributionId}`. Provider dashboards that require return-domain registration must include the final HTTPS frontend. Check configuration and route reachability only; **do not submit a new checkout, payment, contribution, allocation, receipt or refund**. Earlier genuine provider webhook/payment acceptance gaps remain distinct from deployment readiness.

## Zero-cost period and combined hours

Render grants **750 running Free-instance hours per workspace per calendar month**, shared across Free services; unused hours do not roll over. Two always-running services consume 48 hours/day. Conservative full-day bounds for this evaluation: **21–31 December inclusive = 11 × 24 × 2 = 528 hours**; **1–5 January inclusive = 5 × 24 × 2 = 240 hours**. This fits only if December has at least 528 hours remaining and January's other usage leaves at least 240. Use dashboard usage/timezone and actual deployment time; other services and earlier usage reduce capacity. Full-month continuous operation of two services would exceed 750 hours. Do not promise 24/7 availability or use artificial keep-alive traffic.

Free services idle after 15 minutes and may take about a minute to wake. Background matching/payment/expiry workers do not run while the API sleeps; HTTP health/readiness is not evidence that all periodic work ran during sleep. Wake analytics `/health`, then API `/health` and `/health/db` several minutes before the presentation, then retry analytical pages. A cold Python wake can exceed existing per-route deadlines; preserve visible unavailable/retry states. No fake zero charts or speculative long timeout changes.

Free Render filesystems are ephemeral; no marketplace record/image depends on them. Account-specific build/egress limits and service-initiated external-traffic limits also apply. Do not add a payment method or activate paid overages for this task; if no payment method is configured, documented quota exhaustion can suspend services/builds instead. Review workspace Billing/Usage manually. The API media proxy consumes Render outbound bandwidth in addition to Supabase Storage egress; keep image traffic bounded.

Vercel Hobby has free usage limits and non-commercial eligibility. The academic demo must not be represented as a commercial hosted marketplace. Hobby Git integration cannot deploy a private GitHub-organization repository and has commit-author/account restrictions. Inspect account eligibility and repository ownership before selecting Hobby; the lead decides any allowed repository/publishing change. Do not upgrade to Pro or change repository visibility automatically. Existing Supabase Free limits/paused status/storage/egress must also be checked in its dashboard; no new Render Postgres is needed.

## Data, secrets and portability

The primary manifest contains 20 persisted records: 5 TROVE, 3 RELAY, 5 FORGE, 6 HAVEN needs and 1 HAVEN resource. Nine records carry images; needs/tasks are not fabricated photographic inventory. One TROVE record is an intentional private draft, not a public catalogue failure. Persistent media IDs/object paths live in existing Supabase buckets. Newly selected six photographic references and three existing owner photos do not require the lead's source-image folder. API reads still require its server-only Storage configuration. Demonstration manifests containing `localhost` links are reference documents, not runtime data sources; substitute the final frontend origin for walkthrough links, without rewriting hosted records.

Production code uses environment-provided API/analytics/Supabase origins. Local `.env.local`, API User Secrets and loopback defaults remain for development only. Docker contexts exclude `.env*`, Development settings, credentials, build caches, agent/private files and browser artifacts. Vercel project ignore rules exclude local environment/credential/cache/test-browser artifacts. Dockerfiles copy only their service code and publish output; no `F:\\CONFLUMIX-DEMO`, local photo, installed Chrome, PowerShell, WSL or browser profile is required at runtime.

## Verification record and final launch sequence

Current executed results are recorded in [PREPARATION_CHECKS.md](PREPARATION_CHECKS.md). A localhost read confirms hosted persistence through the configured API, not reachability from Render; actual hosted egress/TLS/CORS/OAuth remains a final deployment acceptance gate.

1. Lead reviews/publishes these changes using their own Git workflow; agent performs no Git write.
2. Confirm free quotas and stable Vercel origin, generate server-only analytics key, deploy analytics first, verify public `/health` and anonymous analytical request **401**. Never include the key in a URL.
3. Configure/deploy API, exact CORS origin, session/TLS pool and private Storage credentials; verify `/health`, `/health/db`, unauthenticated protected route **401**, allowed-origin preflight and rejection of an unrelated origin. Ensure lifecycle flag remains false. Do not send a test webhook that would create a payment event.
4. Deploy Vercel with Production environment values; complete Supabase/Google dashboard settings. Check guest discovery/photo rendering, one existing-account login, owner draft read and one real analytical read. Inspect network requests for deployed HTTPS hosts; no laptop must remain available for these requests.
5. Check the selected 20 IDs and nine persistent images using the existing authenticated read-only manifest verification; no seed or data mutation. Verify unrelated-account access still denies private records. Do not repeat comprehensive marketplace acceptance or change records for chart population.
6. Verify server secrets are absent from browser bundles/logs, record actual URLs/quota use, leave evaluator instructions for cold starts and prepare to remove/suspend only hosted demo services after 5 January under separate lead direction. Preserve Supabase data/accounts/payment history.

## Official references checked 21 December 2026

- [Render Free services, shared hours, idle/egress limits](https://render.com/docs/free)
- [Render Docker deployments](https://render.com/docs/docker), [web-service ports](https://render.com/docs/web-services), [private-network limitations](https://render.com/docs/private-network)
- [Vercel Hobby](https://vercel.com/docs/plans/hobby), [Hobby Git integration eligibility](https://vercel.com/docs/git#using-hobby-teams)
- [Supabase Google OAuth](https://supabase.com/docs/guides/auth/social-sign-in/auth-google), [redirect matching](https://supabase.com/docs/guides/auth/redirect-urls)
- [Next.js maintainer advisories](https://github.com/vercel/next.js/security/advisories), [SheetJS official distribution](https://docs.sheetjs.com/docs/getting-started/installation/nodejs/)
