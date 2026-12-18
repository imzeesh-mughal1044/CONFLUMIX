# HAVEN Group 2 source inspection — 2026-12-18

Status: historical source inspection. The lead subsequently supplied BE-DON-02 (DON-06/DON-07/DON-12) and approved implementation/migrations. See [current contract and evidence](BE_DON_02_VERIFICATION.md); initial missing-source notes below are historical.

## Authorization and dependency

The lead's Group 2 request authorizes complete implementation and routine additive migrations within the approved group. It explicitly requires the exact backend specification and prohibits invented group requirements. Migration approval is already supplied; another routine approval is unnecessary. The missing input is the actual group definition, including associated pages and discovery/matching boundaries.

The three local `FOR AGENT` references are the SRS PDF, Blueprints PDF and Data Science Enhancement DOCX. Their extracted content was inspected. The Blueprints PDF defines frontend Group 34 (DON-06 and DON-07), not BE-DON-02. No `BE-DON` backend definition was found in that PDF. Group 1 required the lead to supply its backend definition separately. Requested the equivalent Group 2 text/path before implementation.

## Source traceability

- SRS §9.4, FR-HV-031–056: resource need publication/management, requested/offered/accepted/allocated/fulfilled separation, permitted edits/pause/close/cancel and retained identifiers/history.
- SRS §9.5: public need discovery/filtering; assignment to Group 2 is not confirmed.
- SRS §9.6: resource matching/notifications; assignment to Group 2 is not confirmed.
- Blueprint frontend Group 34: DON-06 Post a Resource Need and DON-07 Need Details. This does not establish backend-group allocation.
- PRD FR-DON-002/003/004/005/008: resource requests, category attributes, condition rules, lifecycle and discovery. These are product requirements, not proof of backend-group boundaries.
- Lead override retained: complete operational profile enables access/publication, with authenticity separate and no manual approval prerequisite. Ownership, suspension and security restrictions remain mandatory.

## Data Science applicability candidates

The complete HAVEN B.1–B.6 section was reviewed, including tables in the extracted DOCX source. Final group applicability awaits its approved associated pages.

| Exact identifier / section | Applicable dataset and output | Scope boundary |
| --- | --- | --- |
| DON-07, B.5 Need Details | Selected need plus distinct linked completed handovers; compatible-unit requested/fulfilled/unmet summary and safe fulfilment percentage | Direct candidate for need details; approved/scheduled contributions never count as received |
| DON-12, B.2 Donation Dashboard | Existing authorized natural-grain records, weekly activity, allocation quantities, handover outcomes | Preserve Group 1 implementation; connect new needs without fabricating later producers |
| DON-11, B.1 Urgency and Cause Match Checker | Eligible supply/demand by category/unit, urgency/locality, shortages and unmatched counts | Only if assigned matching/checker pages belong to this group |
| DS-05, B.3 Donation Insights | Demand, gaps, response-time EDA and recorded handovers | Page/group assignment unconfirmed |
| DON-02, B.4 Explore Donation Resources | Available resource category/locality distributions | Resource discovery, not automatically need discovery |
| DON-09, B.6 Manage Donation Claims | Claim outcomes and processing durations | Claims workflow; do not implement prematurely |

No invented enhancement identifier or completion claim. Table-specific statistical/visual requirements must be rechecked from the DOCX during implementation.

## Verified hosted and source baseline

Read-only Supabase MCP confirmed project `ddjwwkhvtcmuwkjjukbk`; latest migration is `20261218054915_haven_organization_profiles`. It must not be reapplied.

Existing `app.donation_need` contains organization/requester/category/locality references, title/description/intended use, required/fulfilled quantities and unit, urgency/date/context, handover/handling information, JSON attributes, status, approval/publication timestamps, version and audit timestamps. Existing match/allocation/handover records reference needs directly or through allocations. Reuse these identities and relationships.

Hosted checks enforce positive requested quantity and fulfilled quantity between zero and requested; statuses currently proposed/approved/matched/allocated/fulfilled/closed/rejected. Draft/paused/cancelled and completion-based publication need deliberate compatibility design after scope confirmation. Need RLS is currently disabled; browser-denial grants and future API ownership must be explicitly verified rather than assumed. Storage policies were read without changes.

Existing `/donations/needs/new` renders the browser prototype `DonationNeedForm`; organization Studio currently links Overview/Profile/HAVEN home. Group 1 `HavenAnalyticsSource` reads existing need rows at natural grain. Preserve profile handlers, private documents, existing analytics and all uncommitted work. Shared notification seen/read contracts and shared payment boundary documentation were inspected; no shared payment changes are authorized.

## Work and verification performed

Read-only Git status/log, source/reference inspection and hosted project/migration/schema/constraint/Storage-policy reads only. No application implementation, migration, record write, fixture, payment or service startup occurred. No Group 2 test is claimed. Existing developer services were not stopped or restarted. Port ownership inspection returned no usable output in the restricted environment; no service lifecycle assertion is made.

Next dependency: exact approved BE-DON-02 definition, its associated pages and backend requirements. Continue from this inspection when supplied, using the existing migration authorization.
