"""Reconcile the private Word blueprint into a conservative, reviewable inventory.

No database access, secret values, account mutations, or compliance inference from
keyword counts. Evidence mappings below describe this audit, not automated proof.
"""
import argparse
import csv
import re
from collections import Counter
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

parser = argparse.ArgumentParser()
parser.add_argument("--document", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args()
ns = {"w": "http://schemas.openxmlformats.org/wordprocessingml/2006/main"}
with ZipFile(args.document) as archive:
    root = ET.fromstring(archive.read("word/document.xml"))
paragraphs = ["".join(t.text or "" for t in p.findall(".//w:t", ns)).strip()
              for p in root.findall(".//w:p", ns)]
controls, section = [], ""
for text in filter(None, paragraphs):
    if re.match(r"^\d+\.\s+[A-Z]", text):
        section = text
    elif match := re.match(r"^(\d+\.\d+)\s+(.+)$", text):
        controls.append(dict(id=match[1], title=match[2], section=section, requirements=[]))
    elif controls:
        controls[-1]["requirements"].append(text)
if len({c["id"] for c in controls}) != len(controls):
    raise ValueError("Duplicate identifiers require manual reconciliation.")

PARTIAL = "PARTIALLY IMPLEMENTED"
VERIFIED = "COMPLETE AND VERIFIED"
UNVERIFIED = "IMPLEMENTED BUT UNVERIFIED"
MISSING = "NOT IMPLEMENTED"
BLOCKED = "BLOCKED — EXTERNAL DEPENDENCY"
NA = "NOT APPLICABLE — JUSTIFIED"

# Section-level evidence is deliberately qualified; one passing domain test is
# not proof that every endpoint satisfies an entire blueprint control.
areas = {
 1: ("All services / development process", "AGENTS.md; docs/CONFLUMIX_SECURITY.md", "Process evidence and source review do not prove consistent project-wide enforcement."),
 2: ("API / React / parsers", "apps/api/ProfileStore.cs; apps/api/LocationEndpoints.cs; apps/api/ProfilePhotoRules.cs", "Parameterized commands, allowlists and typed models exist; exhaustive parser, regex and endpoint verification remains outstanding."),
 3: ("Supabase Auth / Next.js / JWT API", "apps/api/Program.cs; apps/web/src/lib/auth.ts; apps/web/src/lib/supabase/session-persistence.ts", "Provider settings are not available through connected management tools; preserve existing accounts and distinguish SDK behavior from dashboard enforcement."),
 4: ("API / PostgreSQL", "apps/api/HavenOrganizationEndpoints.cs; apps/api/TroveCheckoutEndpoints.cs; docs/database/SECURITY_AND_RLS.md", "Major ownership/participant boundaries have historical tests; complete endpoint, privileged-function and current hosted-grant acceptance remains outstanding."),
 5: ("ASP.NET API / external integrations", "apps/api/Program.cs; apps/api/SafepayWebhookEndpoints.cs; apps/api/AnalyticsRateLimiting.cs", "Typed routes, bounded operations and idempotency exist; full inventory-wide adversarial verification remains outstanding."),
 6: ("PostgreSQL / runtime / operations", "apps/api/DatabaseConnectionPolicy.cs; apps/api/ProductionDeployment.cs; docs/database/SECURITY_AND_RLS.md", "Restricted runtime and transaction patterns exist; current hosted configuration, backups and recovery require independent evidence."),
 7: ("API / Supabase Storage", "apps/api/ProfilePhotoRules.cs; apps/api/TaskAttachmentEndpoints.cs; apps/api/HavenOrganizationEndpoints.cs", "Private storage and file checks exist; all upload families and current Storage policy verification are not interchangeable."),
 8: ("Next.js / React / API", "apps/web/next.config.ts; apps/web/src/proxy.ts; apps/web/src/lib/supabase/session-persistence.ts", "Browser and hosting acceptance must be distinguished; partial CSP is not a strict script policy."),
 9: ("Build / hosting / secret stores", ".gitignore; apps/web/next.config.ts; apps/api/ProductionDeployment.cs", "Public/server configuration is separated, but deployment entitlements, access control, rotation and complete historical secret scans remain unverified."),
 10: ("Conditional AI features", "services/analytics/src/main.py", "Current Python service performs descriptive analytics; no application LLM/model integration was identified."),
 11: ("API / Supabase Auth / edge", "apps/api/Program.cs; apps/api/AnalyticsRateLimiting.cs; apps/api/ForgeIntelligenceEndpoints.cs", "Endpoint budgets and bounded analytics exist; edge protection and authentication-provider controls require separate verification."),
 12: ("Vercel / Render / Supabase deployment", "docs/deployment/FINAL_DEPLOYMENT_GUIDE.md; apps/api/ProductionDeployment.cs", "Deployment guide is preparation evidence, not proof of deployed HTTPS, headers, secrets, backups or account entitlements."),
 13: ("Conditional AI / ML features", "services/analytics/src/main.py", "No application AI/ML feature identified; this section overlaps section 10."),
 14: ("Application logs / hosting operations", "apps/api/Program.cs; apps/api/SafepayWebhookEndpoints.cs", "Application/business logging exists; centralized monitoring, alert delivery and incident drills are not demonstrated."),
 15: ("Dependencies / build / repository administration", "apps/web/package-lock.json; apps/api/Conflumix.Api.csproj; services/analytics/requirements.txt", "Locked manifests and historical audits exist; package audit results, license review and hosted repository permissions are distinct controls."),
 16: ("Production deployment / containers", "deploy/api.Dockerfile; deploy/analytics.Dockerfile; docs/deployment/FINAL_DEPLOYMENT_GUIDE.md", "Prepared configuration is not production acceptance; overlaps section 12 and requires lead-managed deployment."),
 17: ("API / data / analytics privacy", "apps/api/AccountProfileEndpoints.cs; apps/api/HavenIntelligenceEndpoints.cs; docs/database/SECURITY_AND_RLS.md", "Owner-scoped projections and aggregates exist; complete retention/deletion, sharing and privacy acceptance remain outstanding."),
 18: ("Security verification / final acceptance", "docs/security/SECURITY_IMPLEMENTATION_TRACKER.md; docs/testing/FINAL_MARKETPLACE_INTELLIGENCE_VERIFICATION.md", "Historical domain tests are scoped evidence; no comprehensive final security sign-off exists."),
}

overrides = {}
def set_controls(ids, status, gap, correction, approval="None for ordinary source/test work"):
    for identifier in ids.split():
        overrides[identifier] = (status, gap, correction, approval)

set_controls("2.2", NA, "No NoSQL runtime is used.", "Reassess if a NoSQL integration is approved.")
set_controls("2.7", NA, "No user-authored server template execution was identified.", "Reassess before adding a template execution feature.")
set_controls("2.14", NA, "Marketplace descriptions render as plain React text; supported user-authored HTML was not identified.", "Retain escaping; require reviewed sanitization if rich HTML is introduced.")
set_controls("3.2 3.5 11.10", PARTIAL, "Approved minimum is 8 characters for new/reset passwords; no new minimum on existing login. Hosted minimum and provider maximum-byte behavior remain unverified.", "Verify prospective provider minimum=8 and provider maximum behavior in an isolated environment; never reset genuine passwords.", "Lead approval before production Auth setting changes")
set_controls("3.6", MISSING, "Application MFA enrollment/step-up enforcement and recovery acceptance are absent.", "Implement and test optional TOTP enrollment/login challenge before any enforcement; verify recovery.", "Lead approval before mandatory enforcement or provider changes")
set_controls("3.13 3.19", PARTIAL, "Supabase logout revokes refresh sessions; the API verifies JWTs without a live per-session revocation check, so an issued access token can remain valid until expiry.", "Prepare bounded provider-backed sensitive-operation session validation and verify revoked/expired sessions without globally revoking users.", "Approve any session architecture migration or global revocation")
set_controls("3.15 8.6", PARTIAL, "Browser Supabase SSR client requires readable auth cookies; these are not HttpOnly. Secure/SameSite handling is environment dependent.", "Prepare a server-managed BFF migration with CSRF protection, OAuth and refresh compatibility tests; do not simply add HttpOnly to browser SDK cookies.", "Lead approval before activating session architecture migration")
set_controls("3.21", MISSING, "Recent-authentication enforcement for sensitive account changes is not established.", "Verify provider secure-password-change capability and implement supported step-up UX.", "Lead approval for production Auth policy changes")
set_controls("6.4 6.10 12.10 16.10", BLOCKED, "Backup encryption, availability and retention entitlement have not been inspected on the hosted project.", "Lead verifies dashboard entitlements and protected backup/export process, including separate Storage-object recovery.", "Provider/dashboard access; approval for new infrastructure or costs")
set_controls("6.11 18.16", BLOCKED, "No authorized isolated restore environment or fresh restore exercise is available.", "Prepare isolated database plus object-storage recovery exercise and measure actual RPO/RTO.", "Explicit lead approval before restore")
set_controls("6.14 17.7", PARTIAL, "Business-history preservation and some retention concepts exist, but comprehensive approved retention periods and automated maintenance do not.", "Agree per-class retention and legal/business holds; test dry-run inventory before any deletion.", "Explicit approval for scheduled deletion, destructive retention or migrations")
set_controls("7.6", BLOCKED, "File signatures/dimensions are validated; no independent malware scanner is operational.", "Approve a maintained scanner/quarantine architecture and deployment resources; fail closed for scan-required files; use isolated harmless scanner tests.", "Approve scanner infrastructure, resources, credentials and any policy/schema change")
set_controls("8.3 12.9 16.7", PARTIAL, "Full script/style/source CSP enforcement and production violation review remain outstanding; basic framing/object restrictions are a separate subset.", "Inventory resources, test report-only policy, then approve strict enforcement with compatible Next.js rendering.")
set_controls("11.5", BLOCKED, "No configured server-verified CAPTCHA or equivalent authentication bot protection was found.", "Prepare targeted Supabase-supported CAPTCHA integration after keys and provider configuration are approved.", "Provider keys/dashboard configuration; no production bypass")
set_controls("12.5 16.3", BLOCKED, "Blueprint account-removal text conflicts with this assignment's explicit preservation of genuine academic demonstration accounts.", "Lead distinguishes production disposable test identities from intentionally preserved demonstration accounts; do not delete either during this task.", "Lead decision and separate approval for account changes")
set_controls("14.11", BLOCKED, "No tested central alert destination or successful alert-delivery evidence exists.", "Use existing hosting alerts where available; approve destination/configuration and perform a bounded delivery drill.", "Hosting/alert destination configuration")
set_controls("14.15", PARTIAL, "Security instructions exist, but a rehearsed incident response procedure is not evidenced.", "Document contain/report/rotate-with-approval/recover/preserve-evidence steps and complete an isolated drill.")
set_controls("15.9", PARTIAL, "No complete recorded license review for current dependencies was found.", "Produce and review dependency/license inventory before release.")
set_controls("15.12 12.13 16.11", BLOCKED, "Repository and deployment access settings are controlled by the project lead and were not inspected remotely.", "Lead reviews membership, deployment access and protected settings; no agent Git/GitHub changes.", "Lead-managed repository/hosting review")
set_controls("18.18", BLOCKED, "Applicable gaps and external verification remain open; final security sign-off cannot be granted.", "Close critical/high gaps and review all scoped evidence and limitations before release.", "Lead review after outstanding dependencies close")

# New evidence is deliberately narrow. These are local controls; their deployment
# counterparts retain independent blocked/unverified status in sections 12/16.
final_controls = {
 "1.10": (VERIFIED, "scripts/Build-SecurityControlInventory.py; docs/security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv", "247 unique controls / 18 sections extracted; outstanding gaps and proposed corrections tracked. Ongoing maintenance still required."),
 "11.1": (VERIFIED, "apps/api/ApiRequestProtection.cs; tests/backend/RequestProtection.Tests/Program.cs", "Local per-process quotas, account/network separation, HTTP 429/Retry-After and liveness availability verified. Distributed/edge capacity is not certified."),
 "14.4": (VERIFIED, "apps/api/ApiRequestProtection.cs; tests/backend/RequestProtection.Tests/Program.cs", "API middleware records UTC/method/route template/status/duration/reference; fixture verifies query and concrete identifier exclusion. Central alerting and other log sources remain separate controls."),
 "16.13": (UNVERIFIED, "deploy/api.Dockerfile; deploy/analytics.Dockerfile", "Non-root container configuration exists; no local Docker engine/container build or deployed container acceptance was available."),
}

rows = []
for c in controls:
    number = int(c["id"].split(".")[0])
    component, source, gap = areas[number]
    status, correction, approval = PARTIAL, "Complete scoped implementation and verification for every requirement in this row.", "None for ordinary source/test work"
    if number in (12, 16):
        status, approval = BLOCKED, "Lead-managed deployment and hosted configuration acceptance"
    if number in (10, 13):
        status = NA
        correction = "Reassess applicability before approving application AI/ML functionality."
    if c["id"] == "10.1":
        status = UNVERIFIED
        correction = "Preserve descriptive-only scope; reassess when requirements change."
    if c["id"] in overrides:
        status, gap, correction, approval = overrides[c["id"]]
    for evidence in source.split("; "):
        if not Path(evidence).exists():
            raise FileNotFoundError(evidence)
    baseline_status = status
    if c["id"] == "11.1":
        baseline_status = MISSING
    if c["id"] in final_controls:
        status, source, gap = final_controls[c["id"]]
        if status == VERIFIED:
            correction = "Maintain the locally verified control; review deployment counterparts separately."
    rows.append({
        "control_id": c["id"], "document_section": c["section"],
        "requirement_summary": c["title"], "full_requirement": " | ".join(c["requirements"]),
        "component": component, "applicability": "Conditional feature absent" if status == NA else "Applicable",
        "baseline_status": baseline_status, "current_status": status, "source_evidence": source,
        "existing_verification": "Fresh scoped local verification in final report; deployment counterparts remain separate." if status == VERIFIED else "Historical scoped source/test notes only; inspect cited documents. Not a whole-control pass.",
        "identified_gap": gap, "proposed_correction": correction,
        "priority": "P1" if number in (2, 3, 4, 5, 7, 8, 11) else "P2",
        "required_approval": approval, "final_status": status,
        "final_implementation_evidence": source,
        "final_verification_evidence": "docs/testing/NON_FUNCTIONAL_REQUIREMENTS_VERIFICATION.md (see explicit coverage limits)",
        "remaining_limitation": gap,
    })
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open("w", newline="", encoding="utf-8-sig") as stream:
    writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
    writer.writeheader()
    writer.writerows(rows)
print(f"Extracted {len(controls)} unique controls in {len({c['section'] for c in controls})} sections.")
for status, count in Counter(r["final_status"] for r in rows).items():
    print(f"{status}: {count}")
