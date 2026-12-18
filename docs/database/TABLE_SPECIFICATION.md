# Table Specification

## BE-DON-01 private extensions (2026-12-18)

Applied `20261218054915`: `app.haven_organization_profile` has organization PK, unique shared-account owner, creator-composite FK, bounded JSON profile, positive version, completion and update timestamps. `app.haven_organization_document` has document PK, profile FK, constrained kind/path/name/MIME/size, creation and soft-removal timestamps, organization index and one-current-logo uniqueness. Both use owner RLS, runtime-only narrow grants and no browser access. Full column constraints are authoritative in the canonical migration. [Contract/tests](BE_DON_01_VERIFICATION.md).

> **Status: REVIEW DRAFT.** Column-level specification derived from
> [`schema.sql`](./schema.sql). If this document and the DDL disagree, the DDL
> is authoritative and this file must be corrected. Types are PostgreSQL types.

Conventions: `NN` = NOT NULL, `PK` = primary key, `FK` = foreign key, `UQ` =
unique, `CK` = check. Defaults are shown as `= value`. `timestamptz` columns
default to `now()` unless stated. All UUID PKs use `gen_random_uuid()`.

---

## 1. `ref` schema

### `ref.locality`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `name` | text | NN | | Display name |
| `slug` | text | NN | | UQ `uq_locality_slug` |
| `city` | text | | | |
| `region` | text | | | |
| `country` | text | NN | `'Pakistan'` | |
| `latitude` | numeric(9,6) | | | CK −90..90 |
| `longitude` | numeric(9,6) | | | CK −180..180 |
| `is_active` | boolean | NN | true | |
| `created_at` / `updated_at` | timestamptz | NN | now() | Trigger-maintained |

### `ref.role`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `key` | text | NN | | UQ `uq_role_key` |
| `name` | text | NN | | |
| `description` | text | | | |
| `is_system` | boolean | NN | true | |
| `created_at` | timestamptz | NN | now() | |

Global roles only. Buyer/seller/solver/donor are contextual, not stored here.

### `ref.category`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `mode` | text | NN | | CK `trove,reuse,forge,haven` |
| `parent_id` | uuid | | | FK → self, `ON DELETE RESTRICT` |
| `name` | text | NN | | |
| `slug` | text | NN | | UQ `(mode, slug)` |
| `description` | text | | | |
| `sort_order` | integer | NN | 0 | |
| `is_active` | boolean | NN | true | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

CK: not self-parent. Mode-scoped taxonomy; TROVE/RELAY/HAVEN share structure,
not rows.

### `ref.category_attribute_definition`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `category_id` | uuid | NN | | FK → `ref.category` CASCADE |
| `key` | text | NN | | UQ `(category_id, key)` |
| `label` | text | NN | | |
| `data_type` | text | NN | | CK `text,number,boolean,single_choice,multi_choice,date,dimension` |
| `unit` | text | | | |
| `is_required` | boolean | NN | false | |
| `allowed_values` | jsonb | | | CK array when present |
| `validation` | jsonb | | | Free-form validation rules |
| `sort_order` | integer | NN | 0 | |
| `is_active` | boolean | NN | true | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

CK: choice types require `allowed_values`.

### `ref.skill`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `name` | text | NN | | |
| `slug` | text | NN | | UQ |
| `group_name` | text | | | |
| `is_active` | boolean | NN | true | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `ref.return_reason`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `code` | text | NN | | UQ `uq_return_reason_code` |
| `label` | text | NN | | |
| `sort_order` | integer | NN | 0 | |
| `is_active` | boolean | NN | true | |

### `ref.checklist_template_item`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `category_id` | uuid | NN | | FK → `ref.category` CASCADE |
| `label` | text | NN | | UQ `(category_id, label)` |
| `description` | text | | | |
| `sort_order` | integer | NN | 0 | |
| `is_active` | boolean | NN | true | |

### `ref.notification_type`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `code` | text | NN | | UQ; FK target for notifications |
| `label` | text | NN | | |
| `default_in_app` | boolean | NN | true | |
| `default_email` | boolean | NN | false | |

---

## 2. Shared identity and account (`app`)

### `app.app_user`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `auth_user_id` | uuid | | | FK → `auth.users(id)` `ON DELETE SET NULL` |
| `email` | text | NN | | Synchronized; not identity |
| `status` | text | NN | `'pending'` | CK `pending,active,suspended,deleted` |
| `last_seen_at` | timestamptz | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Indexes: unique partial `uq_app_user_auth_user_id (auth_user_id) WHERE NOT NULL`;
`idx_app_user_email_lower (lower(email))`.
CK: `status <> 'active' OR auth_user_id IS NOT NULL`.

### `app.uploaded_asset`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `owner_user_id` | uuid | | | FK → `app_user` SET NULL |
| `purpose` | text | NN | | CK listed purposes |
| `bucket` | text | NN | | Storage bucket |
| `object_path` | text | NN | | UQ `(bucket, object_path)` |
| `original_filename` | text | | | |
| `mime_type` | text | NN | | |
| `byte_size` | bigint | NN | | CK > 0 |
| `visibility` | text | NN | `'private'` | CK `public,private,restricted` |
| `moderation_status` | text | NN | `'pending'` | CK `pending,approved,rejected` |
| `created_at` / `updated_at` | timestamptz | NN | now() | |
| `deleted_at` | timestamptz | | | Soft delete |

`purpose` ∈ `profile_avatar, store_logo, store_banner, product_image,
product_video, reuse_image, donation_image, task_attachment,
verification_document, other`.

### `app.user_profile`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `user_id` | uuid | NN | | PK, FK → `app_user` CASCADE |
| `full_name` | text | | | |
| `display_name` | text | NN | | CK length 1..80 (trimmed) |
| `bio` | text | | | |
| `avatar_asset_id` | uuid | | | FK → `uploaded_asset` SET NULL |
| `locality_id` | uuid | | | FK → `ref.locality` SET NULL |
| `phone` | text | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.user_setting`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `user_id` | uuid | NN | | PK, FK → `app_user` CASCADE |
| `public_profile_enabled` | boolean | NN | false | |
| `contact_visibility` | text | NN | `'workflow_only'` | CK `private,workflow_only,public` |
| `locale` | text | NN | `'en'` | |
| `timezone` | text | NN | `'Asia/Karachi'` | |
| `notification_in_app` | boolean | NN | true | |
| `notification_email` | boolean | NN | false | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.user_address`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `user_id` | uuid | NN | | FK → `app_user` CASCADE |
| `label` | text | | | |
| `recipient_name` | text | | | |
| `line1` | text | NN | | |
| `line2` | text | | | |
| `city` | text | | | |
| `locality_id` | uuid | | | FK → `ref.locality` SET NULL |
| `postal_code` | text | | | |
| `country` | text | NN | `'Pakistan'` | |
| `is_default` | boolean | NN | false | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Index: unique partial `uq_user_address_default (user_id) WHERE is_default`.

### `app.user_role`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `user_id` | uuid | NN | | PK part, FK → `app_user` CASCADE |
| `role_id` | uuid | NN | | PK part, FK → `ref.role` RESTRICT |
| `granted_by` | uuid | | | FK → `app_user` SET NULL |
| `granted_at` | timestamptz | NN | now() | |

Composite PK `(user_id, role_id)`.

### `app.user_status_history`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `user_id` | uuid | NN | | FK → `app_user` CASCADE |
| `from_status` | text | | | |
| `to_status` | text | NN | | CK same status set |
| `reason` | text | | | |
| `actor_user_id` | uuid | | | FK → `app_user` SET NULL |
| `occurred_at` | timestamptz | NN | now() | |

Index: `(user_id, occurred_at DESC)`.

### `app.notification`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `recipient_user_id` | uuid | NN | | FK → `app_user` CASCADE |
| `type_code` | text | NN | | FK → `ref.notification_type(code)` RESTRICT |
| `title` | text | NN | | |
| `body` | text | | | |
| `entity_type` | text | | | Polymorphic deep-link type |
| `entity_id` | uuid | | | Polymorphic target (API-validated) |
| `deep_link` | text | | | |
| `read_at` | timestamptz | | | |
| `created_at` | timestamptz | NN | now() | |

Indexes: `(recipient_user_id, created_at DESC)`; partial unread.

### `app.notification_preference`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `user_id` | uuid | NN | | PK part, FK CASCADE |
| `type_code` | text | NN | | PK part, FK CASCADE |
| `in_app_enabled` | boolean | NN | true | |
| `email_enabled` | boolean | NN | false | |

### `app.verification_request`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `subject_user_id` | uuid | | | FK → `app_user` SET NULL |
| `organization_id` | uuid | | | FK added after `app.organization` |
| `verification_type` | text | NN | | CK `seller_identity,business,organization` |
| `status` | text | NN | `'pending'` | CK `pending,under_review,approved,rejected,requires_changes,cancelled` |
| `submitted_at` | timestamptz | NN | now() | |
| `reviewed_by` | uuid | | | FK → `app_user` SET NULL |
| `reviewed_at` | timestamptz | | | |
| `decision_reason` | text | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

CK: at least one subject. Index `(status, submitted_at)`.

### `app.verification_document`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `verification_request_id` | uuid | NN | | FK CASCADE |
| `asset_id` | uuid | NN | | FK → `uploaded_asset` RESTRICT |
| `document_type` | text | NN | | |
| `created_at` | timestamptz | NN | now() | |

UQ `(verification_request_id, asset_id)`.

---

## 3. Seller participation and stores

### `app.seller_profile`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `user_id` | uuid | NN | | FK → `app_user` CASCADE; UQ |
| `seller_type` | text | NN | | CK `individual,business` |
| `legal_name` | text | | | |
| `display_name` | text | NN | | |
| `business_type` | text | | | CK `retailer,wholesaler,manufacturer,distributor,other` |
| `registration_reference` | text | | | Not required for every seller |
| `identity_status` | text | NN | `'not_submitted'` | CK six values |
| `contact_email` / `contact_phone` | text | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.seller_participation`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `seller_profile_id` | uuid | NN | | FK CASCADE |
| `mode` | text | NN | | CK `trove,reuse`; UQ `(profile, mode)` |
| `status` | text | NN | `'interested'` | CK `interested,onboarding,active,suspended,withdrawn` |
| `verification_status` | text | NN | `'unverified'` | CK `unverified,basic_verified_citizen,local_business_verified,rejected` |
| `started_at` / `completed_at` | timestamptz | | | |
| `reuse_interest_at` | timestamptz | | | RELAY interest tracked separately |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.store`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `seller_profile_id` | uuid | NN | | FK RESTRICT |
| `mode` | text | NN | `'trove'` | CK `trove,reuse` |
| `name` | text | NN | | |
| `slug` | text | NN | | UQ `(mode, slug)` |
| `description` | text | | | |
| `logo_asset_id` / `banner_asset_id` | uuid | | | FK SET NULL |
| `locality_id` | uuid | | | FK SET NULL |
| `public_contact` | text | | | |
| `store_address` | text | | | |
| `delivery_options` | text[] | NN | `'{}'` | |
| `payment_method` | text | | | |
| `return_policy` | text | | | |
| `status` | text | NN | `'draft'` | CK `draft,active,suspended,closed` |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Partial unique: one non-closed store per seller per mode.

### `app.shop_section`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `store_id` | uuid | NN | | FK CASCADE |
| `name` | text | NN | | CK length 1..50 |
| `sort_order` | smallint | NN | | CK 1..30; UQ `(store_id, sort_order)` |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Unique lower-name per store. Max 30 sections enforced without a trigger.

---

## 4. Organizations

### `app.organization`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `name` | text | NN | | |
| `slug` | text | NN | | UQ |
| `organization_type` | text | | | CK `ngo,non_profit,community_center,welfare_shelter,other` |
| `description` | text | | | |
| `registration_reference` | text | | | |
| `locality_id` | uuid | | | FK SET NULL |
| `contact_email` / `contact_phone` | text | | | |
| `verification_status` | text | NN | `'unverified'` | CK `unverified,pending,verified,rejected,suspended` |
| `verified_by` | uuid | | | FK → `app_user` SET NULL |
| `verified_at` | timestamptz | | | |
| `created_by` | uuid | | | FK → `app_user` SET NULL |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.organization_member`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `organization_id` | uuid | NN | | PK part, FK CASCADE |
| `user_id` | uuid | NN | | PK part, FK CASCADE |
| `role` | text | NN | | CK `owner,manager,representative,viewer` |
| `status` | text | NN | `'active'` | CK `invited,active,suspended,removed` |
| `joined_at` | timestamptz | NN | now() | |

Partial unique: one active owner per organization.

---

## 5. Cross-mode item identity

### `app.item`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `owner_user_id` | uuid | NN | | FK RESTRICT |
| `canonical_title` | text | NN | | |
| `origin_mode` | text | NN | | CK `trove,reuse,haven` |
| `current_mode` | text | NN | | CK `trove,reuse,haven` |
| `current_state` | text | NN | `'active'` | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.item_transition`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `item_id` | uuid | NN | | FK RESTRICT |
| `sequence` | integer | NN | | CK > 0; UQ `(item_id, sequence)` |
| `source_mode` | text | NN | | CK `trove,reuse` |
| `source_type` | text | NN | | CK `product_listing,reuse_listing` |
| `source_id` | uuid | NN | | |
| `target_mode` | text | NN | | CK `reuse,haven` |
| `target_type` | text | NN | | CK `reuse_listing,donation_resource` |
| `target_id` | uuid | | | Null until created |
| `actor_user_id` | uuid | NN | | FK RESTRICT |
| `reason` | text | | | |
| `provenance_snapshot` | jsonb | NN | `'{}'` | |
| `status` | text | NN | `'pending'` | CK `pending,confirmed,cancelled,failed` |
| `confirmed_at` | timestamptz | | | |
| `created_at` | timestamptz | NN | now() | |

CK: source/target modes differ. Partial unique `(source_type, source_id)` for
`pending,confirmed`. Index `(item_id, sequence)`.

---

## 6. TROVE

### `app.product_listing`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `store_id` | uuid | NN | | FK RESTRICT |
| `seller_profile_id` | uuid | NN | | FK RESTRICT |
| `item_id` | uuid | | | FK SET NULL |
| `section_id` | uuid | | | FK → `shop_section` SET NULL |
| `category_id` | uuid | NN | | FK RESTRICT |
| `locality_id` | uuid | | | FK SET NULL (denormalized from store) |
| `title` | text | NN | | |
| `slug` | text | NN | | UQ `(store_id, slug)` |
| `description` | text | NN | | |
| `price` | numeric(14,2) | NN | | CK ≥ 0 |
| `currency` | char(3) | NN | `'PKR'` | |
| `sku` | text | | | Partial UQ `(store_id, sku)` |
| `stock_quantity` | integer | NN | 0 | CK ≥ 0 |
| `attributes` | jsonb | NN | `'{}'` | CK object |
| `delivery_terms` / `cancellation_terms` / `return_terms` | text | | | |
| `status` | text | NN | `'draft'` | CK `draft,published,deactivated,archived,sold_out` |
| `published_at` | timestamptz | | | |
| `version` | integer | NN | 1 | CK > 0 |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Indexes: `(store_id, status, updated_at DESC)`, `(category_id, status)`,
`(locality_id, status)`, partial `(price) WHERE status='published'`, GIN trigram
on `title`.

### `app.product_media`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `listing_id` | uuid | NN | | FK CASCADE |
| `asset_id` | uuid | NN | | FK RESTRICT |
| `kind` | text | NN | `'image'` | CK `image,video` |
| `sort_order` | integer | NN | 0 | |
| `is_primary` | boolean | NN | false | |
| `created_at` | timestamptz | NN | now() | |

UQ `(listing_id, asset_id)`; partial unique primary.

### `app.listing_variant`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `listing_id` | uuid | NN | | FK CASCADE |
| `sku` | text | | | Partial UQ `(listing_id, sku)` |
| `label` | text | NN | | |
| `price` | numeric(14,2) | NN | | CK ≥ 0 |
| `stock_quantity` | integer | NN | 0 | CK ≥ 0 |
| `attributes` | jsonb | NN | `'{}'` | CK object |
| `is_active` | boolean | NN | true | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.promotion`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `store_id` | uuid | NN | | FK CASCADE |
| `name` | text | NN | | |
| `discount_type` | text | NN | | CK `percentage,fixed` |
| `discount_value` | numeric(14,2) | NN | | CK > 0; percentage ≤ 100 |
| `start_date` / `end_date` | date | NN | | CK end ≥ start |
| `enabled` | boolean | NN | true | |
| `created_by` | uuid | | | FK SET NULL |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Index `(store_id, enabled, start_date, end_date)`.

### `app.promotion_scope`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `promotion_id` | uuid | NN | | FK CASCADE |
| `product_listing_id` | uuid | | | FK CASCADE |
| `category_id` | uuid | | | FK CASCADE |

CK: exactly one target. Partial uniques per target type.

### `app.cart`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `buyer_user_id` | uuid | NN | | FK CASCADE |
| `status` | text | NN | `'active'` | CK `active,converted,abandoned` |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Partial unique: one active cart per buyer.

### `app.cart_item`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `cart_id` | uuid | NN | | FK CASCADE |
| `listing_id` | uuid | NN | | FK RESTRICT |
| `variant_id` | uuid | | | FK SET NULL |
| `quantity` | integer | NN | | CK > 0 |
| `unit_price_snapshot` | numeric(14,2) | NN | | CK ≥ 0 |
| `added_at` | timestamptz | NN | now() | |

Expression unique `(cart_id, listing_id, COALESCE(variant_id, zero-uuid))`.

### `app.sales_order`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `reference` | text | NN | | UQ |
| `buyer_user_id` | uuid | NN | | FK RESTRICT |
| `seller_profile_id` | uuid | NN | | FK RESTRICT |
| `store_id` | uuid | NN | | FK RESTRICT |
| `status` | text | NN | `'pending'` | CK order statuses |
| `currency` | char(3) | NN | `'PKR'` | |
| `subtotal` / `discount_total` / `total` | numeric(14,2) | NN | 0 for discount | CK ≥ 0 |
| `payment_state` | text | NN | `'not_collected'` | CK `not_collected,demo_selection_only` |
| `return_policy_snapshot` | text | | | |
| `placed_at` | timestamptz | NN | now() | |
| `completed_at` | timestamptz | | | |
| `version` | integer | NN | 1 | CK > 0 |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Order statuses: `pending,confirmed,processing,completed,cancelled,
return_requested,return_approved,return_rejected,returned`.
Indexes: buyer, seller, `(store_id, status, placed_at DESC)`.

### `app.sales_order_item`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `order_id` | uuid | NN | | FK CASCADE |
| `listing_id` / `variant_id` | uuid | | | FK SET NULL |
| `title_snapshot` | text | NN | | |
| `sku_snapshot` | text | | | |
| `category_name_snapshot` | text | | | |
| `image_asset_id` | uuid | | | FK SET NULL |
| `quantity` | integer | NN | | CK > 0 |
| `unit_price` | numeric(14,2) | NN | | CK ≥ 0 |
| `original_unit_price` | numeric(14,2) | | | Pre-promotion |
| `promotion_name` | text | | | |
| `subtotal` | numeric(14,2) | NN | | CK = unit_price × quantity |

Immutable purchase snapshot.

### `app.sales_order_status_history`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `order_id` | uuid | NN | | FK CASCADE |
| `from_status` / `to_status` | text | | NN (to) | |
| `actor_user_id` | uuid | | | FK SET NULL |
| `actor_role` | text | NN | | CK `buyer,seller,system,admin` |
| `note` | text | | | |
| `occurred_at` | timestamptz | NN | now() | |

Index `(order_id, occurred_at)`.

### `app.order_cancellation`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `order_id` | uuid | NN | | FK CASCADE; UQ (1:1) |
| `actor_user_id` | uuid | | | FK SET NULL |
| `actor_role` | text | NN | | CK `buyer,seller,admin` |
| `reason` | text | | | |
| `inventory_restored` | boolean | NN | false | |
| `cancelled_at` | timestamptz | NN | now() | |

### `app.return_request`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `order_id` / `order_item_id` | uuid | NN | | FK RESTRICT |
| `requested_by` | uuid | | | FK SET NULL |
| `quantity` | integer | NN | | CK > 0 |
| `reason_code` | text | NN | | FK → `ref.return_reason(code)` |
| `explanation` | text | | | |
| `status` | text | NN | `'requested'` | CK `requested,approved,rejected,completed,cancelled` |
| `decided_by` | uuid | | | FK SET NULL |
| `decision_reason` | text | | | |
| `requested_at` / `decided_at` | timestamptz | | now() (requested) | |

Indexes `(order_id)`, `(status, requested_at)`.

### `app.bulk_operation`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `actor_user_id` | uuid | NN | | FK RESTRICT |
| `store_id` | uuid | | | FK RESTRICT |
| `mode` | text | NN | | CK `trove,reuse,haven` |
| `operation_type` | text | NN | | CK `import,set_price,set_quantity,deactivate,archive,export,rollback` |
| `status` | text | NN | `'prepared'` | CK `prepared,preview_ready,executing,completed,partially_failed,failed,cancelled` |
| `parameters` | jsonb | NN | `'{}'` | |
| `preview_token` | text | | | UQ |
| `preview_expires_at` | timestamptz | | | |
| `parent_operation_id` | uuid | | | FK → self SET NULL |
| `executed_at` | timestamptz | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.bulk_operation_item`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `bulk_operation_id` | uuid | NN | | FK CASCADE |
| `entity_type` | text | NN | | CK `product_listing,reuse_listing,donation_resource` |
| `entity_id` | uuid | NN | | Polymorphic (API-validated) |
| `before_values` / `after_values` | jsonb | | | |
| `before_version` | integer | | | |
| `outcome` | text | NN | `'pending'` | CK `pending,applied,skipped,failed,restored` |
| `reason` | text | | | |
| `created_at` | timestamptz | NN | now() | |

UQ `(bulk_operation_id, entity_type, entity_id)`.

### `app.purchase_requirement`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `buyer_user_id` | uuid | NN | | FK CASCADE |
| `category_id` | uuid | NN | | FK RESTRICT |
| `label` | text | | | |
| `requirements` | jsonb | NN | | CK array |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

---

## 7. RELAY

### `app.reuse_listing`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `seller_profile_id` | uuid | NN | | FK RESTRICT |
| `item_id` | uuid | | | FK SET NULL |
| `category_id` | uuid | NN | | FK RESTRICT |
| `locality_id` | uuid | | | FK SET NULL |
| `title` | text | NN | | |
| `slug` | text | NN | | UQ `(seller_profile_id, slug)` |
| `description` | text | NN | | |
| `asking_price` | numeric(14,2) | NN | | CK ≥ 0 |
| `currency` | char(3) | NN | `'PKR'` | |
| `condition` | text | NN | | CK `new,like_new,good,fair,needs_repair,refurbished` |
| `classification` | text | NN | | CK `pre_owned,refurbished,surplus` |
| `seller_type` | text | NN | | CK six seller types |
| `status` | text | NN | `'draft'` | CK `draft,active,reserved,sold,expired,removed,transitioned` |
| `availability` | text | NN | `'available'` | CK `available,temporarily_unavailable,unavailable` |
| `brand` / `model` | text | | | |
| `purchase_date` | date | | | |
| `usage_duration` | text | | | |
| `reason_for_selling` | text | | | |
| `warranty_status` | text | | | |
| `accessories` / `defects` | text[] | NN | `'{}'` | |
| `attributes` | jsonb | NN | `'{}'` | CK object |
| `seller_notes` | text | | | |
| `quantity` | integer | NN | 1 | CK > 0 |
| `negotiable` | boolean | NN | true | |
| `version` | integer | NN | 1 | |
| `published_at` | timestamptz | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Seller types: `individual,local_business,refurbishment_shop,secondary_dealer,
lot_importer,used_vehicle_property_dealer`.
Indexes: status/published, category/status, condition, locality/status, partial
price for active, GIN trigram title.

### `app.reuse_media`

Same shape as `product_media` (`listing_id`, `asset_id`, `sort_order`,
`is_primary`, `created_at`), FK → `reuse_listing` CASCADE. UQ `(listing_id,
asset_id)`; partial unique primary.

### `app.reuse_repair_disclosure`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `listing_id` | uuid | NN | | FK CASCADE |
| `event_date` | date | NN | | |
| `component` | text | NN | | |
| `repair_type` | text | NN | | |
| `classification` | text | NN | | CK `diy,third_party,authorized` |
| `notes` | text | | | |
| `parts_warranty` | text | | | |
| `created_by` | uuid | | | FK SET NULL |
| `created_at` | timestamptz | NN | now() | |

Index `(listing_id, event_date)`.

### `app.reuse_price_history`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `listing_id` | uuid | NN | | FK CASCADE |
| `asking_price` | numeric(14,2) | NN | | CK ≥ 0 |
| `changed_at` | timestamptz | NN | now() | |
| `source` | text | NN | `'manual'` | CK `initial,manual,bulk,promotion` |
| `changed_by` | uuid | | | FK SET NULL |

Index `(listing_id, changed_at)`.

### `app.reuse_negotiation`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `listing_id` | uuid | NN | | FK RESTRICT |
| `buyer_user_id` / `seller_user_id` | uuid | NN | | FK RESTRICT |
| `status` | text | NN | `'open'` | CK `open,accepted,rejected,withdrawn,expired,cancelled` |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

CK parties differ. Partial unique `(listing_id, buyer_user_id) WHERE open`.

### `app.reuse_offer`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `negotiation_id` | uuid | NN | | FK CASCADE |
| `sequence` | integer | NN | | CK > 0; UQ `(negotiation_id, sequence)` |
| `actor_user_id` | uuid | NN | | FK RESTRICT |
| `actor_role` | text | NN | | CK `buyer,seller` |
| `kind` | text | NN | | CK `offer,counteroffer` |
| `amount` | numeric(14,2) | NN | | CK > 0 |
| `currency` | char(3) | NN | `'PKR'` | |
| `message` | text | | | |
| `status` | text | NN | `'pending'` | CK `pending,accepted,rejected,countered,withdrawn,expired` |
| `created_at` | timestamptz | NN | now() | |
| `responded_at` | timestamptz | | | |

Partial unique: one pending offer per negotiation. Index `(negotiation_id,
sequence)`.

### `app.reuse_reservation`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `listing_id` | uuid | NN | | FK RESTRICT |
| `offer_id` | uuid | NN | | FK RESTRICT; UQ (1:1) |
| `holder_user_id` / `seller_user_id` | uuid | NN | | FK RESTRICT |
| `status` | text | NN | `'active'` | CK `active,completed,expired,cancelled,released` |
| `expires_at` | timestamptz | NN | | CK > created_at |
| `created_at` | timestamptz | NN | now() | |
| `released_at` | timestamptz | | | |
| `release_reason` | text | | | |
| `version` | integer | NN | 1 | CK > 0 |

Partial unique: one active reservation per listing.

### `app.reuse_transaction`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `reference` | text | NN | | UQ |
| `listing_id` | uuid | NN | | FK RESTRICT |
| `reservation_id` | uuid | | | FK RESTRICT; UQ |
| `offer_id` | uuid | | | FK RESTRICT; UQ |
| `buyer_user_id` / `seller_user_id` | uuid | NN | | FK RESTRICT |
| `agreed_price` | numeric(14,2) | NN | | CK ≥ 0 |
| `currency` | char(3) | NN | `'PKR'` | |
| `status` | text | NN | `'pending'` | CK `pending,agreed,purchased,handover_scheduled,completed,cancelled,failed` |
| `payment_state` | text | NN | `'not_collected'` | CK simulated values |
| `created_at` / `updated_at` | timestamptz | NN | now() | |
| `completed_at` | timestamptz | | | |

Indexes: buyer, seller.

### `app.reuse_inspection`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `transaction_id` | uuid | NN | | FK CASCADE; UQ |
| `category_id` | uuid | | | FK SET NULL |
| `status` | text | NN | `'pending'` | CK `pending,in_progress,completed,waived` |
| `completed_at` | timestamptz | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

### `app.reuse_inspection_item`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `inspection_id` | uuid | NN | | FK CASCADE |
| `label` | text | NN | | |
| `is_checked` | boolean | NN | false | |
| `notes` | text | | | |
| `sort_order` | integer | NN | 0 | |

### `app.reuse_handover`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `transaction_id` | uuid | NN | | FK CASCADE; UQ |
| `method` | text | NN | | |
| `scheduled_window` | text | | | |
| `location_guidance` | text | | | |
| `status` | text | NN | `'pending_scheduling'` | CK eight states |
| `buyer_confirmed_at` / `seller_confirmed_at` | timestamptz | | | |
| `confirmation_code_hash` | text | | | Hash only |
| `completed_at` | timestamptz | | | |
| `issue_summary` | text | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Handover states: `pending_scheduling,time_proposed,time_confirmed,ready,
awaiting_confirmation,completed,issue_reported,cancelled`.

### `app.reuse_handover_event`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `handover_id` | uuid | NN | | FK CASCADE |
| `from_status` / `to_status` | text | | NN (to) | |
| `actor_user_id` | uuid | | | FK SET NULL |
| `detail` | text | | | |
| `occurred_at` | timestamptz | NN | now() | |

Index `(handover_id, occurred_at)`.

---

## 8. FORGE

### `app.task`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `owner_user_id` | uuid | NN | | FK RESTRICT |
| `category_id` | uuid | | | FK RESTRICT |
| `locality_id` | uuid | | | FK SET NULL |
| `title` | text | NN | | |
| `slug` | text | NN | | UQ `(owner_user_id, slug)` |
| `description` | text | NN | | |
| `expected_outcome` | text | NN | | |
| `expected_deliverable` | text | | | |
| `requirements` | text[] | NN | `'{}'` | |
| `submission_expectation` | text | | | |
| `budget_type` | text | NN | | CK `fixed,hourly` |
| `budget_amount` | numeric(14,2) | | | CK ≥ 0 |
| `currency` | char(3) | NN | `'PKR'` | |
| `deadline` | timestamptz | | | |
| `duration` | text | | | |
| `experience_level` | text | | | CK `beginner,intermediate,expert` |
| `arrangement` | text | NN | `'remote'` | CK `remote,local,hybrid` |
| `status` | text | NN | `'draft'` | CK 13 states |
| `published_at` | timestamptz | | | |
| `version` | integer | NN | 1 | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |
| `closed_at` | timestamptz | | | |

Task states: `draft,published,receiving_proposals,under_review,
solver_selected,in_progress,submitted,revision,completed,closed,cancelled,
expired,disputed`.
Indexes: status/published, category/status, partial deadline for open states, GIN
trigram title.

### `app.task_skill`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `task_id` | uuid | NN | | PK part, FK CASCADE |
| `skill_id` | uuid | NN | | PK part, FK RESTRICT |

### `app.task_proposal`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `task_id` | uuid | NN | | FK CASCADE |
| `solver_user_id` | uuid | NN | | FK RESTRICT |
| `approach` | text | NN | | |
| `experience` | text | | | |
| `completion_date` | date | | | |
| `proposed_compensation` | numeric(14,2) | | | CK ≥ 0 |
| `currency` | char(3) | NN | `'PKR'` | |
| `status` | text | NN | `'draft'` | CK `draft,pending,accepted,rejected,withdrawn,completed` |
| `submitted_at` / `withdrawn_at` | timestamptz | | | |
| `version` | integer | NN | 1 | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Partial unique `(task_id, solver_user_id)` for `pending,accepted`. Indexes
`(task_id, status, submitted_at)`, `(solver_user_id, status)`.

### `app.task_assignment`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `task_id` | uuid | NN | | FK RESTRICT; UQ |
| `proposal_id` | uuid | NN | | FK RESTRICT; UQ |
| `owner_user_id` / `solver_user_id` | uuid | NN | | FK RESTRICT |
| `agreed_compensation` | numeric(14,2) | | | CK ≥ 0 |
| `currency` | char(3) | NN | `'PKR'` | |
| `status` | text | NN | `'active'` | CK `active,completed,cancelled,disputed` |
| `assigned_at` | timestamptz | NN | now() | |
| `ended_at` | timestamptz | | | |

### `app.task_submission`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `task_id` / `assignment_id` | uuid | NN | | FK RESTRICT |
| `version` | integer | NN | | CK > 0; UQ `(task_id, version)` |
| `submitted_by` | uuid | NN | | FK RESTRICT |
| `message` | text | NN | | |
| `deliverable_description` | text | NN | | |
| `completion_notes` | text | | | |
| `links` | text[] | NN | `'{}'` | No file upload |
| `status` | text | NN | `'submitted'` | CK `submitted,revision_requested,accepted,superseded` |
| `submitted_at` | timestamptz | NN | now() | |

### `app.task_revision`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `task_id` / `submission_id` | uuid | NN | | FK RESTRICT |
| `requested_by` | uuid | NN | | FK RESTRICT |
| `instructions` | text | NN | | |
| `requested_at` | timestamptz | NN | now() | |
| `resolved_at` | timestamptz | | | |

Index `(task_id, requested_at)`.

### `app.task_activity`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `task_id` | uuid | NN | | FK CASCADE |
| `event_type` | text | NN | | |
| `actor_user_id` | uuid | | | FK SET NULL |
| `detail` | text | | | |
| `occurred_at` | timestamptz | NN | now() | |

Index `(task_id, occurred_at)`.

### `app.task_completion`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `task_id` / `assignment_id` | uuid | NN | | FK RESTRICT; both UQ |
| `confirmed_by` | uuid | NN | | FK RESTRICT |
| `outcome` | text | NN | `'completed'` | CK `completed,cancelled,disputed` |
| `completed_at` | timestamptz | NN | now() | |

---

## 9. HAVEN

### `app.donation_resource`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `donor_user_id` | uuid | NN | | FK RESTRICT |
| `donor_organization_id` | uuid | | | FK SET NULL |
| `item_id` | uuid | | | FK SET NULL |
| `category_id` | uuid | NN | | FK RESTRICT |
| `locality_id` | uuid | | | FK SET NULL |
| `title` | text | NN | | |
| `slug` | text | NN | | UQ `(donor_user_id, slug)` |
| `description` | text | NN | | |
| `condition` | text | NN | | CK `brand_new_surplus,like_new,good_functional,minor_repair_needed` |
| `total_quantity` / `available_quantity` | numeric(12,3) | NN | | CK 0 ≤ available ≤ total, total > 0 |
| `unit` | text | NN | `'unit'` | |
| `donor_type` | text | NN | | CK `individual,business,organization` |
| `urgency` | text | NN | `'standard'` | CK `priority,standard,none` |
| `is_surplus` | boolean | NN | false | |
| `resale_locked` | boolean | NN | false | |
| `availability` | text | NN | `'available'` | CK `available,limited,unavailable` |
| `handover_method` / `availability_window` / `handover_instructions` / `handling_constraints` | text | | | |
| `attributes` | jsonb | NN | `'{}'` | CK object |
| `status` | text | NN | `'draft'` | CK nine states |
| `published_at` | timestamptz | | | |
| `version` | integer | NN | 1 | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Statuses: `draft,pending_review,active,claim_requested,reserved,
handover_completed,archived,rejected,cancelled`.
Indexes: status/published, category, locality, partial urgency for active, GIN
trigram title.

### `app.donation_media`

Same shape as other media tables; FK → `donation_resource` CASCADE; UQ
`(resource_id, asset_id)`; partial unique primary.

### `app.donation_need`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `requester_user_id` | uuid | NN | | FK RESTRICT |
| `organization_id` | uuid | | | FK SET NULL |
| `category_id` | uuid | NN | | FK RESTRICT |
| `locality_id` | uuid | | | FK SET NULL |
| `title` / `description` | text | NN | | |
| `intended_use` | text | NN | | |
| `quantity_required` / `quantity_fulfilled` | numeric(12,3) | NN | 0 (fulfilled) | CK 0 ≤ fulfilled ≤ required |
| `unit` | text | NN | | |
| `urgency` | text | NN | `'standard'` | CK `urgent,standard` |
| `needed_by` | date | | | |
| `urgency_context` / `handover_requirement` / `handling_constraints` | text | | | |
| `attributes` | jsonb | NN | `'{}'` | CK object |
| `status` | text | NN | `'proposed'` | CK `proposed,approved,matched,allocated,fulfilled,closed,rejected` |
| `approved_by` | uuid | | | FK SET NULL |
| `approved_at` / `published_at` | timestamptz | | | |
| `version` | integer | NN | 1 | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Indexes: `(status, urgency, needed_by)`, category, locality.

### `app.donation_claim`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `resource_id` | uuid | NN | | FK RESTRICT |
| `claimant_user_id` | uuid | NN | | FK RESTRICT |
| `organization_id` | uuid | | | FK SET NULL |
| `requested_quantity` | numeric(12,3) | NN | | CK > 0 |
| `intended_use` | text | NN | | |
| `supporting_information` / `handover_preference` / `handover_notes` | text | | | |
| `status` | text | NN | `'pending'` | CK `pending,approved,rejected,withdrawn,cancelled,completed` |
| `review_flag` | text | | | |
| `decided_by` | uuid | | | FK SET NULL |
| `decision_reason` | text | | | |
| `decided_at` | timestamptz | | | |
| `version` | integer | NN | 1 | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Partial unique `(resource_id, claimant_user_id) WHERE pending`. Indexes
resource/status, claimant/status.

### `app.donation_claim_event`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `claim_id` | uuid | NN | | FK CASCADE |
| `from_status` / `to_status` | text | | NN (to) | |
| `actor_user_id` | uuid | | | FK SET NULL |
| `detail` | text | | | |
| `occurred_at` | timestamptz | NN | now() | |

Index `(claim_id, occurred_at)`.

### `app.donation_allocation`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `resource_id` | uuid | NN | | FK RESTRICT |
| `claim_id` | uuid | NN | | FK RESTRICT |
| `need_id` | uuid | | | FK SET NULL |
| `quantity` | numeric(12,3) | NN | | CK > 0 |
| `status` | text | NN | `'reserved'` | CK `reserved,handed_over,cancelled` |
| `allocated_by` | uuid | | | FK SET NULL |
| `allocated_at` | timestamptz | NN | now() | |

Indexes resource/status, need/status. API must lock resource quantity.

### `app.donation_match`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `need_id` / `resource_id` | uuid | NN | | FK CASCADE |
| `category_compatibility` | text | NN | | CK `compatible,requires_review,incompatible,unknown` |
| `quantity_coverage` | text | NN | | CK `full,partial,insufficient` |
| `locality_compatibility` / `handover_compatibility` | text | NN | | same compatibility CK |
| `potential_quantity` / `remaining_quantity` | numeric(12,3) | | | |
| `explanation` | text | NN | | |
| `review_notes` | jsonb | NN | `'[]'` | |
| `created_at` | timestamptz | NN | now() | |

UQ `(need_id, resource_id)`.

### `app.donation_handover`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `resource_id` / `claim_id` | uuid | NN | | FK RESTRICT |
| `allocation_id` | uuid | | | FK SET NULL |
| `donor_user_id` / `receiver_user_id` | uuid | NN | | FK RESTRICT |
| `organization_id` / `locality_id` | uuid | | | FK SET NULL |
| `quantity` | numeric(12,3) | NN | | CK > 0 |
| `method` | text | NN | | |
| `location_guidance` / `availability_window` / `instructions` | text | | | |
| `status` | text | NN | `'pending_scheduling'` | CK eight states |
| `proposed_at` / `confirmed_at` | timestamptz | | | |
| `confirmation_method` | text | NN | `'none'` | CK `none,code,qr` |
| `confirmation_code_hash` | text | | | Hash only |
| `completed_at` | timestamptz | | | |
| `issue_summary` | text | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Index `(status, created_at)`.

### `app.donation_handover_event`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `handover_id` | uuid | NN | | FK CASCADE |
| `from_status` / `to_status` | text | | NN (to) | |
| `actor_user_id` | uuid | | | FK SET NULL |
| `detail` | text | | | |
| `occurred_at` | timestamptz | NN | now() | |

Index `(handover_id, occurred_at)`.

### `app.donation_impact_record`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `handover_id` | uuid | NN | | FK CASCADE; UQ |
| `recorded_by` | uuid | | | FK SET NULL |
| `recorded_at` | timestamptz | NN | now() | |
| `notes` | text | | | |

### `app.donation_impact_metric`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `impact_record_id` | uuid | NN | | FK CASCADE |
| `metric_key` | text | NN | | UQ `(record, metric_key)` |
| `metric_kind` | text | NN | | CK `recorded,estimated` |
| `numeric_value` | numeric(16,3) | NN | | |
| `unit` | text | NN | | |
| `assumptions` | text | | | Required when estimated |

---

## 10. Shared cross-domain

### `app.saved_item`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `user_id` | uuid | NN | | FK CASCADE |
| `product_listing_id` | uuid | | | FK CASCADE |
| `reuse_listing_id` | uuid | | | FK CASCADE |
| `saved_at` | timestamptz | NN | now() | |

CK exactly one listing. Partial uniques per user/target.

### `app.review`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `author_user_id` / `subject_user_id` | uuid | NN | | FK RESTRICT |
| `mode` | text | NN | | CK `trove,reuse,forge,haven` |
| `sales_order_id` / `reuse_transaction_id` / `task_id` / `donation_handover_id` | uuid | | | FK SET NULL |
| `rating` | smallint | NN | | CK 1..5 |
| `comment` | text | | | |
| `status` | text | NN | `'pending'` | CK `pending,published,hidden,removed` |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

CK exactly one context. Unique `(author, COALESCE(contexts))`.

### `app.activity_record`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `actor_user_id` | uuid | | | FK SET NULL |
| `action` | text | NN | | |
| `entity_type` | text | NN | | Polymorphic |
| `entity_id` | uuid | | | Polymorphic |
| `before_state` / `after_state` | jsonb | | | |
| `reason` | text | | | |
| `correlation_id` | text | | | Request/trace correlation |
| `created_at` | timestamptz | NN | now() | |

Append-only. Indexes entity, actor, created.

### `app.moderation_record`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `target_type` | text | NN | | CK eight target types |
| `target_id` | uuid | NN | | Polymorphic |
| `reporter_user_id` | uuid | | | FK SET NULL |
| `reason` | text | NN | | |
| `status` | text | NN | `'open'` | CK `open,under_review,resolved,dismissed` |
| `moderator_user_id` | uuid | | | FK SET NULL |
| `decision` / `decision_notes` | text | | | |
| `decided_at` | timestamptz | | | |
| `created_at` / `updated_at` | timestamptz | NN | now() | |

Indexes status/created, target.

### `app.idempotency_key`

| Column | Type | Null | Default | Notes |
| --- | --- | --- | --- | --- |
| `id` | uuid | NN | gen_random_uuid() | PK |
| `user_id` | uuid | NN | | FK CASCADE |
| `idempotency_key` | text | NN | | UQ `(user_id, idempotency_key)` |
| `endpoint` | text | NN | | |
| `request_hash` | text | | | |
| `response_status` | integer | | | |
| `response_body` | jsonb | | | |
| `created_at` | timestamptz | NN | now() | |
| `expires_at` | timestamptz | | | Partial index |

---

## 11. Triggers and functions

- `app.set_updated_at()` — sets `NEW.updated_at = now()`.
- `trg_<table>_updated_at` — attached to every table with `updated_at` (see the
  `DO` block in `schema.sql` §11).
- No business-logic triggers are defined. State transitions, ownership and
  cross-row rules belong to the API until a specific rule is hardened.

## 12. Analytics objects

See [`ANALYTICS_DATA_DESIGN.md`](./ANALYTICS_DATA_DESIGN.md) for column lists,
metric definitions and refresh strategy.


## BE-DON-02 (2026-12-18)

`donation_need` retains its identity/FKs/authoritative receipt/version, extending cause/resource/beneficiary-group/delivery/source/condition/request identity fields and explicit current-phase states. `haven_need_event` stores append-only per-version snapshots; `haven_need_document` stores private typed metadata/soft-removal. Narrow runtime authoring grants exclude receipt/owner mutations. [Constraints and relationships](BE_DON_02_VERIFICATION.md).


2026-12-18 BE-DON-06 additive tables/fields: nullable bounded object `donation_need.marketplace_requirements` with source keys trove/reuse; `haven_listing_opportunity` need/seller FKs, exactly-one marketplace listing FK, six-decimal score [0,1], positive potential quantity, active/eligible-unconfirmed/decision/fingerprint/evidence and timestamps, unique need/listing partial indexes; private singleton `haven_matching_state.completed_at`; native `donation_match.is_active/evaluated_at`. Original constraints and IDs retained. [Exact reviewed migrations](BE_DON_06_VERIFICATION.md).
