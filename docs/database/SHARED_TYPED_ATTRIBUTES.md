# Shared typed attributes — 21 December 2026

Applied to the approved project `ddjwwkhvtcmuwkjjukbk` as migration
`20261220213732_shared_typed_attribute_metadata`. SQL is retained in
`migrations/SHARED_TYPED_ATTRIBUTE_METADATA.sql` and the matching Supabase migration.

This extends the existing definition `validation` JSON with a versioned `typed`
contract. It does not replace the existing definition/value tables or JSONB maps,
change existing storage discriminators, rewrite operational values, or change
grants, RLS, default privileges, workflow states or lifecycle activation.

## Coverage and compatibility

- Complete report: 23 TROVE, 35 RELAY and 40 FORGE classifications; 1,479 assigned fields.
- Existing HAVEN taxonomy: nine approved fields retained separately.
- 1,243 existing active definitions receive metadata; 245 missing definitions are
  added (240 existing FORGE authoring fields and five split TROVE specifications).
- Total definitions after application: 1,517, including 29 untouched historical or
  otherwise unmatched definitions. No retired definition was reactivated.
- RELAY labels with explanatory suffixes reuse their existing active IDs and labels.
  Two retired exact-label matches were correctly mapped to active equivalents.
  No category was created or renamed.
- Existing `data_type`, unit, requiredness and allowed-values fields remain intact.
  The original 1,272-definition shape checksum before and during the rolled-back
  rehearsal was `6bb1e4e3d8e845313e5854de7bda9147`.
- New FORGE required flags preserve the existing authoring controls' first two
  required fields. Legacy `field-N` aliases are derived from exact category/label
  matches, not guessed by position across categories.
- Missing descriptive choice catalogues are explicitly extensible, with bounded
  custom values. No invented brands/options or system-controlled statuses are seeded.

## Value contract

API validators enforce booleans, integers, decimals, dates, zoned datetimes, HTTP(S)
URLs, single/multiple choices, measurements, ranges and dimensions. Unknown metadata
versions fail closed. Units are explicit and checked against the shared C# registry.
Dimensions use separate components; FORGE visual dimensions have width and height.
SI GB/TB and explicit binary GiB/TiB are distinct. Pixels are not physical lengths;
mass and volume, charge and energy, calendar months and days are not interchangeable.
The cup unit is explicitly `cup (250 ml)`; BTU/h uses the international-table power
factor. Original entered units are preserved; normalization is used for comparisons.

Numeric JSON values are stored as decimals, with exact text at browser attribute
boundaries to avoid JavaScript rounding. This conversion is restricted to attribute
payloads and does not change financial or domain fields. Server-owned snapshots
permit unchanged historical values to remain unchanged. A submitted ID does not
grant that exception. Changed values must satisfy the current definition; unknown
new keys and duplicate alias/ID submissions are rejected.

## Verification and remaining acceptance

Hosted preflight inspected columns, constraints, trigger, ACLs, policies and default
privileges. The transactional rehearsal applied the seed twice, checked all 1,488
typed definitions, preserved the original shape checksum and rolled back. Application
succeeded; postflight found 1,488 typed definitions, zero inactive typed definitions,
unchanged reference ACLs, denied browser reads and runtime SELECT without UPDATE.
The live HAVEN options endpoint returns the filtered metadata successfully.

The C# suite passed 4,561 offline checks including every seeded contract/unit,
legacy preservation, precision, duplicate keys, required nulls and invalid dimensions.
These are not evidence of authenticated authoring persistence. Genuine authenticated
create/edit/publish and refresh acceptance remains outstanding without approved
automated account configuration. Lifecycle writes remain disabled.

Recovery: failed preflight/application rolls back transactionally. After successful
application, do not delete definitions referenced by records or blindly remove typed
metadata. Use a reviewed additive correction, preserving historical values and IDs.

## Final shared-platform demonstration checkpoint — 2026-12-21

Fresh READ ONLY counts:149680 locations,249693 aliases,149680 provenance,1488 typed definitions,zero orphans. Structured TROVE numeric values and FORGE category fields persisted through normal APIs; original roles/schema unchanged. Four existing applied migration results retained; no replay/import/DDL. Administrative migration-history/default-privilege/Storage-policy reinspection unavailable without MCP. Full authenticated write acceptance remains incomplete. [Evidence](../testing/FINAL_SHARED_PLATFORM_ACCEPTANCE.md).
