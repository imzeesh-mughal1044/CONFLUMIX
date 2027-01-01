# Files and storage — 29 December 2026

Existing API paths use restricted Storage, record/participant ownership and per-family type/size validation. Profile-photo rules validate image structure/dimensions and signatures; FORGE attachments have a different signature-based allowlist including PDF. These families must not be represented as equally validated. Private TROVE media remains in `product-media`; public eligible images use the server proxy. The first-pass access limitation is superseded by the continuation's thirteen Storage-policy catalog records and independent bucket metadata reads described below.

New default API request cap is 8 MiB, with existing smaller endpoint limits and stored-file bounds retained. Python accepts structured analytical rows, not untrusted image files. No object was uploaded, deleted, made public, relabelled clean or moved by this assignment.

**A real scanning engine remains unavailable.** The continuation implements the clamd protocol adapter and fail-closed upload integration, tested with an explicitly identified emulator. This is not a genuine ClamAV/EICAR acceptance. Signature checks, parsing and antivirus remain distinct controls; no always-clean fallback exists.

## Continuation upload-family audit

| Family / source | Storage and access | Content controls | Scanner boundary / remaining gap |
|---|---|---|---|
| Shared account / `AccountProfileEndpoints`, `ProfilePhotoRules` | Private `forge-profile-media`; account ownership and public-profile eligibility on reads |5MiB; PNG/JPEG/WebP structural rules; PNG/JPEG pixel bounds; WebP parsing differs | Multipart middleware before storage; complete image-family equivalence is not claimed |
| FORGE profile / `ForgeProfileEndpoints` | Same private profile bucket; current profile/actor checks |5MiB, signature/MIME and `ProfilePhotoRules` | Multipart middleware; preserve ordinary-account profile access |
| Seller verification / `SellerDocumentVerifier`, onboarding | Private `seller-verification`; uploader JWT, exact auth-user path prefix and record association |5MiB, supported image extension/MIME/signature; not a generic PDF or full raster decoder | Enabled scanner reads actual bounded bytes before association; directly uploaded object remains private |
| Shop logos/banners / seller shop endpoints + verifier | `seller-shop-media` is public; actor/store registration remains owner-checked |5MiB supported image checks | Association can require scan, but direct public Storage upload occurs earlier. Durable quarantine/public-release policy needs reviewed Storage changes before claiming prevention of all unscanned distribution |
| TROVE / RELAY media / product/listing endpoints + verifier | Private `product-media`; owner signed reads; eligible public API proxy |5MiB, exact owner path, image/MP4 MIME/signature; existing publication checks | Enabled scanner before media association; no historical object relabelling. Public proxy has existing60s visibility cache; private/signed images excluded from new Next optimization |
| FORGE task supporting files / `TaskAttachmentEndpoints` | Private `forge-task-attachments`; task/participant checks |5MiB; image/PDF signatures and metadata; safe object names | Multipart guard; supporting/execution download paths must retain their separate participant rules |
| FORGE deliverables / `TaskExecutionAttachments`, `ForgePrivateStorage` | Private attachments; selected solver/workspace/version and participant checks |5MiB; extension and signature/MIME correspondence; download naming/header controls | Multipart guard; antivirus is not document sanitization |
| HAVEN organization documents/logo / `HavenOrganizationEndpoints` | Private `haven-organization-documents`; organization owner and document-kind checks |5MiB PNG/JPEG/WebP/PDF; logo restricted to images | Multipart guard; does not confer legal organization certification |
| HAVEN need documents / `HavenNeedEndpoints` | Private `haven-need-documents`; organization/need association, private download |5MiB images/PDF, signature/MIME; maximum10 active need attachments | Multipart guard; public projections do not disclose object paths |
| HAVEN resource images / `HavenResourceMedia` | Private `haven-resource-media`; resource ownership/version on upload and eligible proxy reads |5MiB image signature/MIME; current `If-Match` version | Multipart guard; public resource delivery remains distinct from private owner authoring |
| Bulk/import files | Browser parsing → existing bounded JSON contracts | Domain/row/operation validation; spreadsheet dependency advisories tracked separately | Not a persisted multipart asset; do not claim the middleware scans browser-parsed spreadsheet data |

`UploadMalwareScanner` is disabled by default. When enabled it permits loopback clamd only, validates signature freshness (24h), bounds a file to5MiB, one active scan, configurable2–30s scan timeout, eight multipart files and30s overall release deadline. Unknown, stale, failed, timed-out and unavailable results cannot become clean. Detected files do not reach the storage/business handler. The middleware's temporary buffered form is not a durable quarantine system. Seller verifier integration covers the separate JSON registration of already uploaded objects; it does not change Storage policy.

Hosted metadata confirms eight buckets with5MiB limits, all private except the shop-media bucket above. Restricted-role direct `storage.buckets` access remains denied42501; no grant was broadened. Existing owner URLs retain3,600s validity; batching uses the supported owner SDK `createSignedUrls`, at most100 paths per serial batch, no persisted URL cache and no public bucket conversion. Independent live signing/expiry acceptance is recorded in the final verification report, rather than inferred from SDK invocation.

Infrastructure, signatures, harmless real-engine acceptance and durable quarantine/release design are covered by the [single consolidated approval register](../testing/NON_FUNCTIONAL_PENDING_APPROVALS.md). Existing assets remain untouched.

## Proposed scanner/quarantine gate — not activated

- Select a maintained engine and confirm actual memory, CPU, signature-update, timeout and hosting costs against the chosen free service. A local-only scanner does not establish production scanning. Additional infrastructure/resources require lead approval.
- Define a private quarantine state for new scan-required high-risk uploads and a service identity with only the needed read/write scope. Publish no unscanned supporting documents as trusted. Preserve existing stored showcase assets and their references.
- Return explicit pending/unavailable/error states; scanning timeout or missing definitions must never produce a clean verdict. Bound concurrency, bytes and scan duration, and log only operation/category/result/correlation identifiers.
- Prepare exact schema/Storage-policy changes only after selecting this architecture; migrations and privileges require separate approval. Do not invent a migration for an unchosen service.
- Verify clean/rejected/unavailable/timeout/replay behavior using isolated fixtures and a harmless standard test artifact where supported. Never use real malware or genuine private documents in an external scanner test.

No scanner deployment, policy migration or quarantine database change was approved or performed. This remains an explicit release limitation.

## Continuation evidence - 30 December 2026

Actual Windows and Ubuntu WSL inspection found no ClamAV command/service or signatures. The machine has about7.88GiB physical RAM with only264MiB available during the observed build; WSL virtual availability is not additional physical capacity. Existing assets remain in their original private/public workflows. The source adapter17 protocol tests and BFF bounded upload fixtures use emulation/fake transport, not real malware detection or Storage writes. QUARANTINE_AND_ENGINE_ACCEPTANCE_PLAN.md defines immutable private staging, scan/release states, all upload families and approval prerequisites. Public shop direct uploads still require quarantine work before scanner-dependent enforcement; no bucket was made public or existing asset moved.


### Configuration09 upload and resource security —31 December2026

Existing clamd adapter reused, still default-off. Multipart filename/type/content/
size admission now runs even without scanning; two active upload requests and two
direct-object verifications, no waiting queues, bounded deadlines and actual-byte
validation. WebP dimensions and CSV formula-prefix escaping strengthened.
Backend build0 warnings/errors; UploadScanning55 isolated (including real ASP.NET
buffer cleanup, fake engine/Storage); SharedAccount50; Python23; frontend typecheck
pass/lint0 errors5 unchanged-file warnings; live12/12 negative/read-only checks.
No genuine engine/EICAR or durable quarantine acceptance. No private files sent
externally. Seven buckets private, shop bucket public, hosted limits/policies
unchanged. Current machine8072MiB total/941MiB available; installation not safe
against cited engine guidance. See CONFIGURATION_09_HANDOVER.md,
CONFIGURATION_09_RESOURCE_CAPACITY.md and CONFIGURATION_09_MALWARE_SCANNING.md
under docs/security. No status promotion:96 totals23/71/2;247 totals5/2/174/35/31.
Full requirement bodies preserved. No evaluator/freshness changes or additional
refresh; backup/global security activations remain deferred. Stop at09.
