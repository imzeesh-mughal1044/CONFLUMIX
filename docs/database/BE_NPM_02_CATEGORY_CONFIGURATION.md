# BE-NPM-02 category configuration

Status: implementation and hosted schema deployment complete; live browser
acceptance remains pending.

## Ownership and persistence

The shared TROVE taxonomy remains in `ref.category` and
`ref.category_attribute_definition`. Ordinary sellers cannot modify those
records. A seller's configuration is stored under one
`app.seller_category_configuration` connected to the authenticated seller
profile and TROVE store. Selection and custom-definition records reference that
configuration, so they cannot become global taxonomy entries.

The approved schema was applied to project `ddjwwkhvtcmuwkjjukbk` through the
project-scoped Supabase MCP connection. Hosted history assigned versions
`20261206214459` (`be_npm_02_category_configuration`) and `20261206214805`
(`be_npm_02_narrow_category_privileges`). Local migration filenames match those
hosted versions. The second migration is required because hosted default
privileges initially granted full CRUD to `conflumix_app`; it explicitly
replaces those inherited grants with the endpoint-specific operations below.

Database ownership is enforced with composite keys. A configuration's
`store_id`, `seller_profile_id`, and `mode` must match one `app.store` row.
Custom-category parentage and custom-attribute category references include the
configuration ID, preventing cross-seller references even if API validation is
bypassed. Runtime grants are operation-specific; `PUBLIC`, `anon`, and
`authenticated` retain no access.

The restricted runtime role was exercised with inserts, updates, reads and
selection deletes inside a rollback-only database smoke test. Attempts to
update selection rows or delete configuration/custom-definition rows were
required to fail with insufficient privilege. The test completed and retained
no records.

## API contracts

All routes require the existing Supabase JWT bearer authentication. The API
derives the account, seller profile and TROVE store; clients do not send a
seller or store ID.

- `GET /api/seller/trove/categories` returns active TROVE parent categories,
  children and typed standard definitions plus the current seller's versioned
  configuration.
- `PUT /api/seller/trove/categories/configuration` atomically replaces the
  submitted selections and active custom definitions. It accepts `version`,
  `complete`, `categoryIds`, `attributeIds`, `customCategories`, and
  `customAttributes`. A stale version returns HTTP 409.
- `GET /api/seller/trove/categories/effective/{categoryId}` returns the
  deterministic effective field list for future BE-NPM-03 listing forms.

Expected validation failures return HTTP 400, unauthenticated calls return 401,
ineligible sellers return 403, stale writes or protected-field changes return
409, and unavailable database infrastructure returns 503.

## Attribute resolution

For a TROVE subcategory, effective fields are ordered by `sort_order`, label and
stable ID. Resolution combines:

1. active definitions on its parent category;
2. active definitions on the selected subcategory;
3. active seller-owned definitions targeting that category.

Stable UUIDs—not labels—are used for relationships. Required flags, numeric
types, units, categorical options, and missing values remain distinct. This is
the structured foundation for listing validation and later descriptive
analytics; it does not create scores or fabricated activity.

## Safe changes

Seller-owned definitions are deactivated rather than physically deleted.
Before a definition is removed, or its key, type, unit or options change, the
API checks persisted listing attribute JSON for that definition. Referenced
definitions remain protected. Shared reference definitions are never edited by
seller operations.

## Manual acceptance after hosted migration

1. Sign in as a completed TROVE seller and open
   `/dashboard/seller-center/new-products/categories`.
2. Select a parent and subcategory, add each of the five supported custom field
   types, save a draft, refresh, and verify restoration.
3. Complete setup and verify navigation to `/dashboard/new-products`.
4. Sign out/in and use a second device; verify restoration.
5. Repeat with a second seller and verify neither account can retrieve or
   overwrite the other's configuration.
6. Attempt duplicate names, invalid IDs, one-option selection fields, stale
   versions, and removal/type changes for a field used by a listing.
7. Verify RELAY taxonomy, shop sections, onboarding and existing analytics are
   unchanged.
