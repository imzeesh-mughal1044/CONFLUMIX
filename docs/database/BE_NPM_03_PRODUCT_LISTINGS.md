# BE-NPM-03 Product Listing Persistence

Hosted migration: `20261207042923_be_npm_03_product_listing_integration`.

The existing `app.product_listing`, `app.product_media` and `app.uploaded_asset`
entities are reused. `product_listing` can now reference exactly one standard or
seller custom category. `app.product_attribute_value` stores typed values separately
from immutable definition snapshots while retaining foreign keys to standard or
seller-owned definitions. Owner/update and public-status indexes support API reads.

The private `product-media` bucket accepts JPEG, PNG and WebP objects up to 5 MiB.
Authenticated Storage policies permit insert/read/delete only below the caller's
Supabase UUID folder. Business records are never exposed to browser database roles;
the restricted ASP.NET runtime role performs parameterized DML.

Publication remains an API-controlled transition after deterministic validation.
No seed or smoke-test product rows were retained during deployment verification.

Product media order is persisted in `app.product_media.sort_order`; exactly the
first ordered image is marked `is_primary` by the authenticated API operation.
New browser selections are uploaded before their media identifiers are included in
that ordering operation, so temporary client identifiers are never submitted as
database media identifiers.

## Product publishing integration (2026-12-07)

The authenticated ASP.NET Core API is the authoritative write boundary for drafts,
typed attribute values, media attachment/order, quality validation and publication.
Create requests use a browser-generated product UUID as an idempotency key; retries
return the existing owner-scoped draft instead of creating a duplicate. Updates and
publication require the current integer version. Publication is a transactionally
validated `draft` to `published` transition and never trusts browser quality state.

Media rows are serialized by locking the owning listing before attachment. Reorder
accepts the complete, unique media identifier set and makes its first item the sole
front image. Deleting media compacts positions and promotes the next image. No schema,
grant, policy or migration change was required for this correction.

Product section references must be UUIDs from the persisted `app.shop_section`
records of the seller's active store. The listing picker uses the authenticated
sections API; browser-local prototype section IDs are not valid references.
This correction required no schema or hosted database change.

The media-attach response supplies the persisted `app.product_media.id` used by
the subsequent exact-order request. The frontend no longer derives that ID from
a second product readback. No database or Storage policy change was needed.

## Corrective lifecycle integration (2026-12-07)

The store-scoped SKU index remains unchanged. Its known uniqueness conflict now
maps to HTTP 409; an owner-scoped same-ID retry returns the saved draft. The client
records product ID/version before media operations, and uploads replacements before
removing omitted media. Publication requires 1–20 images (each at most 5 MiB) and
exactly one front image. Seller listing GET is owner-scoped; public reads exclude
drafts and raw private Storage paths. The public image proxy needs a server-only
Supabase secret absent from local API user secrets. No migration was applied.

## Quality-page correction (2026-12-07)

Draft `8fbace1f-dcd2-4cad-ae49-829e1b380124` was found as a draft, version 1, with three attached JPEGs and one primary image. The quality page's signed Storage thumbnails used `next/image` without an allowed remote host, causing an `Invalid src prop` render error. Those thumbnails now bypass Next image optimization; API-load failures remain distinct from missing listings. No product status or database record was changed during this correction.

After a successful publish response, the quality page uses the returned status and version directly; it does not perform another category or Storage read before navigating to the public product route.

## Published detail visibility (2026-12-08)

Hosted listing `8fbace1f-dcd2-4cad-ae49-829e1b380124` is published, has three ordered media associations, and belongs to the active store section `Infinix`. The public product and store catalogue API responses include it. The public page previously crashed because its fixture-only requirement-field map had no entry for the persisted `Smartphones` subcategory. The detail API and frontend now carry the three media URLs, stored attribute values and seller policies into the existing product view. Live browser verification remains pending. The current local API's private image proxy returns HTTP 503 until its server-only `Supabase:SecretKey` is configured; do not expose that key to the browser or make the private bucket public.

The seller reported duplicate-SKU errors for `RM-001` and `RM-0001` before reaching this draft. The inspected draft currently stores `RM-0001`; this observation does not establish a numerical-only rule. SKU normalization and uniqueness were not changed in this correction.
### Shared media delivery standard (2026-12-08)

Published product media remains in the private `product-media` bucket because the
same bucket also contains draft media. Public catalogue, detail and storefront
requests therefore use the ASP.NET Core `/api/trove/products/{id}/images/{mediaId}`
proxy. The API validates published ownership and MIME/size limits, then fetches the
object with the server-only `Supabase:SecretKey`; this key must never be placed in
browser or `NEXT_PUBLIC_*` configuration. Authenticated seller views may use a
short-lived signed URL for editing and previews. Database rows retain stable object
paths and media ordering; browser blob URLs are never persisted.

### BE-RUS-02 TROVE edit correction (2026-12-11)

The existing update statement set `status='draft'` and `published_at=null` for every edit, including published products. BE-RUS-02 removes that reset and revalidates an edited published product before commit. The edit form returns to public detail when the updated product remains published. No SKU, order snapshot or media schema was changed. Authenticated TROVE edit regression remains pending a configured test seller; see [BE-RUS-02 verification](BE_RUS_02_VERIFICATION.md).
