# Relationships

## BE-DON-01 pending relationships (2026-12-18)

Applied `20261218054915`: existing organization `(id,created_by)` → new profile `(organization_id,owner_user_id)` composite FK; unique profile owner references the shared account. Private document metadata references the organization profile and a server-generated private Storage key. Existing organization membership remains authoritative. No duplicate account identity, seller prerequisite, review/payment entity or self-verification state was added. [Source and evidence](BE_DON_01_VERIFICATION.md).

## 1. Cardinality notation

- `1:1` — exactly/at most one child per parent (usually a unique FK).
- `1:N` — many children per parent.
- `N:M` — junction table.
- `0..1:N` — optional parent.

Delete behavior is part of the relationship contract:

| Behavior | Meaning |
| --- | --- |
| `CASCADE` | Child is owned by the parent and removed with it |
| `RESTRICT` | Deletion is blocked while children exist |
| `SET NULL` | Child survives, reference is cleared |

History and financial records use `RESTRICT` or `SET NULL`; purely owned
composition (media, event logs, cart lines) uses `CASCADE`.

## 2. Identity and account

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `auth.users` | `app.app_user` | 1:0..1 | `auth_user_id` | SET NULL |
| `app.app_user` | `app.user_profile` | 1:1 | `user_id` (PK) | CASCADE |
| `app.app_user` | `app.user_setting` | 1:1 | `user_id` (PK) | CASCADE |
| `app.app_user` | `app.user_address` | 1:N | `user_id` | CASCADE |
| `app.app_user` | `app.user_role` | 1:N | `user_id` | CASCADE |
| `ref.role` | `app.user_role` | 1:N | `role_id` | RESTRICT |
| `app.app_user` | `app.user_status_history` | 1:N | `user_id` | CASCADE |
| `app.app_user` | `app.notification` | 1:N | `recipient_user_id` | CASCADE |
| `ref.notification_type` | `app.notification` | 1:N | `type_code` | RESTRICT |
| `app.app_user` | `app.notification_preference` | 1:N | `user_id` | CASCADE |
| `ref.notification_type` | `app.notification_preference` | 1:N | `type_code` | CASCADE |
| `app.app_user` | `app.uploaded_asset` | 1:N | `owner_user_id` | SET NULL |
| `app.uploaded_asset` | `app.user_profile` | 1:0..1 | `avatar_asset_id` | SET NULL |
| `ref.locality` | `app.user_profile` | 1:N | `locality_id` | SET NULL |
| `app.app_user` | `app.verification_request` | 1:N | `subject_user_id` | SET NULL |
| `app.app_user` | `app.verification_request` | 1:N | `reviewed_by` | SET NULL |
| `app.verification_request` | `app.verification_document` | 1:N | `verification_request_id` | CASCADE |
| `app.uploaded_asset` | `app.verification_document` | 1:N | `asset_id` | RESTRICT |

Notes:

- `app.app_user.auth_user_id` is unique (partial). An auth user maps to at most
  one app user; an app user may temporarily have none (`pending`/`deleted`).
- `uq_user_address_default` and `uq_app_user_auth_user_id` are partial uniques,
  not FKs.

### Constraint interactions to be aware of

- Hard-deleting a `auth.users` row while the matching `app.app_user` is `active`
  is blocked: `ON DELETE SET NULL` would null `auth_user_id` and violate
  `ck_app_user_active_has_auth`. Set the account to `deleted`/`suspended` first.
- Hard-deleting an `app.app_user` that is the only subject of a
  `verification_request` is blocked: `subject_user_id` would be set null and
  violate `ck_verif_subject`. Use account soft-delete; verification records are
  retained for audit.
- These blocks are intentional. Business history should survive account changes.

## 3. Seller and stores

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `app.app_user` | `app.seller_profile` | 1:0..1 | `user_id` (UQ) | CASCADE |
| `app.seller_profile` | `app.seller_participation` | 1:N (≤2) | `seller_profile_id` | CASCADE |
| `app.seller_profile` | `app.store` | 1:N (≤1 per mode) | `seller_profile_id` | RESTRICT |
| `app.store` | `app.shop_section` | 1:N (≤30) | `store_id` | CASCADE |
| `app.store` | `app.product_listing` | 1:N | `store_id` | RESTRICT |
| `app.shop_section` | `app.product_listing` | 1:N | `section_id` | SET NULL |
| `app.store` | `app.promotion` | 1:N | `store_id` | CASCADE |
| `app.store` | `app.sales_order` | 1:N | `store_id` | RESTRICT |

Constraints:

- `UQ (seller_profile_id, mode)` on participation.
- Partial unique: one non-closed store per `(seller_profile_id, mode)`.
- `UQ (store_id, sort_order)` plus `CHECK sort_order BETWEEN 1 AND 30` enforces
  the 30-section maximum.
- `UQ (store_id, slug)` on listings.

## 4. Organizations

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `app.app_user` | `app.organization` | 1:N | `created_by`, `verified_by` | SET NULL |
| `ref.locality` | `app.organization` | 1:N | `locality_id` | SET NULL |
| `app.organization` | `app.organization_member` | 1:N | `organization_id` | CASCADE |
| `app.app_user` | `app.organization_member` | 1:N | `user_id` | CASCADE |
| `app.organization` | `app.verification_request` | 1:N | `organization_id` | SET NULL |
| `app.organization` | `app.donation_resource` | 1:N | `donor_organization_id` | SET NULL |
| `app.organization` | `app.donation_need` | 1:N | `organization_id` | SET NULL |
| `app.organization` | `app.donation_claim` | 1:N | `organization_id` | SET NULL |
| `app.organization` | `app.donation_handover` | 1:N | `organization_id` | SET NULL |

Partial unique: one active `owner` per organization.

## 5. Cross-mode item identity

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `app.app_user` | `app.item` | 1:N | `owner_user_id` | RESTRICT |
| `app.item` | `app.item_transition` | 1:N | `item_id` | RESTRICT |
| `app.app_user` | `app.item_transition` | 1:N | `actor_user_id` | RESTRICT |
| `app.item` | `app.product_listing` | 1:N | `item_id` | SET NULL |
| `app.item` | `app.reuse_listing` | 1:N | `item_id` | SET NULL |
| `app.item` | `app.donation_resource` | 1:N | `item_id` | SET NULL |

`app.item_transition.source_id` / `target_id` are **polymorphic** (validated by
the API). The `source_type`/`target_type` CHECKs constrain the allowed pairings.
A partial unique index `(source_type, source_id) WHERE status IN
('pending','confirmed')` guarantees at most one open/confirmed outgoing
transition per source record.

Allowed transitions (encoded in CHECKs): `trove→reuse`, `trove→haven`,
`reuse→haven`. Source modes exclude `haven`; target modes exclude `trove`.

## 6. TROVE

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `ref.category` | `app.product_listing` | 1:N | `category_id` | RESTRICT |
| `ref.locality` | `app.product_listing` | 1:N | `locality_id` | SET NULL |
| `app.product_listing` | `app.product_media` | 1:N | `listing_id` | CASCADE |
| `app.uploaded_asset` | `app.product_media` | 1:N | `asset_id` | RESTRICT |
| `app.product_listing` | `app.listing_variant` | 1:N | `listing_id` | CASCADE |
| `app.promotion` | `app.promotion_scope` | 1:N | `promotion_id` | CASCADE |
| `app.product_listing` | `app.promotion_scope` | 1:N | `product_listing_id` | CASCADE |
| `ref.category` | `app.promotion_scope` | 1:N | `category_id` | CASCADE |
| `app.app_user` | `app.cart` | 1:N (≤1 active) | `buyer_user_id` | CASCADE |
| `app.cart` | `app.cart_item` | 1:N | `cart_id` | CASCADE |
| `app.product_listing` | `app.cart_item` | 1:N | `listing_id` | RESTRICT |
| `app.listing_variant` | `app.cart_item` | 1:N | `variant_id` | SET NULL |
| `app.app_user` | `app.sales_order` | 1:N | `buyer_user_id` | RESTRICT |
| `app.seller_profile` | `app.sales_order` | 1:N | `seller_profile_id` | RESTRICT |
| `app.sales_order` | `app.sales_order_item` | 1:N | `order_id` | CASCADE |
| `app.product_listing` | `app.sales_order_item` | 1:N | `listing_id` | SET NULL |
| `app.listing_variant` | `app.sales_order_item` | 1:N | `variant_id` | SET NULL |
| `app.uploaded_asset` | `app.sales_order_item` | 1:N | `image_asset_id` | SET NULL |
| `app.sales_order` | `app.sales_order_status_history` | 1:N | `order_id` | CASCADE |
| `app.sales_order` | `app.order_cancellation` | 1:0..1 | `order_id` (UQ) | CASCADE |
| `app.sales_order` | `app.return_request` | 1:N | `order_id` | RESTRICT |
| `app.sales_order_item` | `app.return_request` | 1:N | `order_item_id` | RESTRICT |
| `ref.return_reason` | `app.return_request` | 1:N | `reason_code` | RESTRICT |
| `app.app_user` | `app.bulk_operation` | 1:N | `actor_user_id` | RESTRICT |
| `app.store` | `app.bulk_operation` | 1:N | `store_id` | RESTRICT |
| `app.bulk_operation` | `app.bulk_operation_item` | 1:N | `bulk_operation_id` | CASCADE |
| `app.bulk_operation` | `app.bulk_operation` | 1:N | `parent_operation_id` | SET NULL |
| `app.app_user` | `app.purchase_requirement` | 1:N | `buyer_user_id` | CASCADE |
| `ref.category` | `app.purchase_requirement` | 1:N | `category_id` | RESTRICT |

Constraints:

- `app.promotion_scope` CHECK: exactly one of product/category; partial uniques
  prevent duplicate scopes.
- `app.cart_item` expression unique on `(cart_id, listing_id, COALESCE(variant))`.
- `app.sales_order_item.subtotal = unit_price * quantity` CHECK.

## 7. RELAY

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `ref.category` | `app.reuse_listing` | 1:N | `category_id` | RESTRICT |
| `ref.locality` | `app.reuse_listing` | 1:N | `locality_id` | SET NULL |
| `app.reuse_listing` | `app.reuse_media` | 1:N | `listing_id` | CASCADE |
| `app.uploaded_asset` | `app.reuse_media` | 1:N | `asset_id` | RESTRICT |
| `app.reuse_listing` | `app.reuse_repair_disclosure` | 1:N | `listing_id` | CASCADE |
| `app.reuse_listing` | `app.reuse_price_history` | 1:N | `listing_id` | CASCADE |
| `app.reuse_listing` | `app.reuse_negotiation` | 1:N | `listing_id` | RESTRICT |
| `app.app_user` | `app.reuse_negotiation` | 1:N | `buyer_user_id`, `seller_user_id` | RESTRICT |
| `app.reuse_negotiation` | `app.reuse_offer` | 1:N | `negotiation_id` | CASCADE |
| `app.app_user` | `app.reuse_offer` | 1:N | `actor_user_id` | RESTRICT |
| `app.reuse_listing` | `app.reuse_reservation` | 1:N | `listing_id` | RESTRICT |
| `app.reuse_offer` | `app.reuse_reservation` | 1:0..1 | `offer_id` (UQ) | RESTRICT |
| `app.reuse_listing` | `app.reuse_transaction` | 1:N | `listing_id` | RESTRICT |
| `app.reuse_reservation` | `app.reuse_transaction` | 1:0..1 | `reservation_id` (UQ) | RESTRICT |
| `app.reuse_offer` | `app.reuse_transaction` | 1:0..1 | `offer_id` (UQ) | RESTRICT |
| `app.reuse_transaction` | `app.reuse_inspection` | 1:0..1 | `transaction_id` (UQ) | CASCADE |
| `ref.category` | `app.reuse_inspection` | 1:N | `category_id` | SET NULL |
| `app.reuse_inspection` | `app.reuse_inspection_item` | 1:N | `inspection_id` | CASCADE |
| `app.reuse_transaction` | `app.reuse_handover` | 1:0..1 | `transaction_id` (UQ) | CASCADE |
| `app.reuse_handover` | `app.reuse_handover_event` | 1:N | `handover_id` | CASCADE |

Constraints:

- `CHECK buyer_user_id <> seller_user_id` on negotiation.
- Partial unique: one open negotiation per `(listing_id, buyer_user_id)`.
- Partial unique: one pending offer per negotiation.
- Partial unique: one active reservation per listing.
- Reservation `expires_at > created_at`.

## 8. FORGE

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `app.app_user` | `app.task` | 1:N | `owner_user_id` | RESTRICT |
| `ref.category` | `app.task` | 1:N | `category_id` | RESTRICT |
| `ref.locality` | `app.task` | 1:N | `locality_id` | SET NULL |
| `app.task` | `app.task_skill` | 1:N | `task_id` | CASCADE |
| `ref.skill` | `app.task_skill` | 1:N | `skill_id` | RESTRICT |
| `app.task` | `app.task_proposal` | 1:N | `task_id` | CASCADE |
| `app.app_user` | `app.task_proposal` | 1:N | `solver_user_id` | RESTRICT |
| `app.task` | `app.task_assignment` | 1:0..1 | `task_id` (UQ) | RESTRICT |
| `app.task_proposal` | `app.task_assignment` | 1:0..1 | `proposal_id` (UQ) | RESTRICT |
| `app.app_user` | `app.task_assignment` | 1:N | `owner_user_id`, `solver_user_id` | RESTRICT |
| `app.task` | `app.task_submission` | 1:N | `task_id` | RESTRICT |
| `app.task_assignment` | `app.task_submission` | 1:N | `assignment_id` | RESTRICT |
| `app.app_user` | `app.task_submission` | 1:N | `submitted_by` | RESTRICT |
| `app.task` | `app.task_revision` | 1:N | `task_id` | RESTRICT |
| `app.task_submission` | `app.task_revision` | 1:N | `submission_id` | RESTRICT |
| `app.task` | `app.task_activity` | 1:N | `task_id` | CASCADE |
| `app.task` | `app.task_completion` | 1:0..1 | `task_id` (UQ) | RESTRICT |
| `app.task_assignment` | `app.task_completion` | 1:0..1 | `assignment_id` (UQ) | RESTRICT |

Constraints:

- Partial unique: one open (`pending`/`accepted`) proposal per `(task_id,
  solver_user_id)`.
- `UQ (task_id, version)` on submissions.
- One assignment per task and per proposal.

## 9. HAVEN

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `app.app_user` | `app.donation_resource` | 1:N | `donor_user_id` | RESTRICT |
| `ref.category` | `app.donation_resource` | 1:N | `category_id` | RESTRICT |
| `ref.locality` | `app.donation_resource` | 1:N | `locality_id` | SET NULL |
| `app.donation_resource` | `app.donation_media` | 1:N | `resource_id` | CASCADE |
| `app.uploaded_asset` | `app.donation_media` | 1:N | `asset_id` | RESTRICT |
| `app.app_user` | `app.donation_need` | 1:N | `requester_user_id` | RESTRICT |
| `ref.category` | `app.donation_need` | 1:N | `category_id` | RESTRICT |
| `ref.locality` | `app.donation_need` | 1:N | `locality_id` | SET NULL |
| `app.donation_resource` | `app.donation_claim` | 1:N | `resource_id` | RESTRICT |
| `app.app_user` | `app.donation_claim` | 1:N | `claimant_user_id` | RESTRICT |
| `app.donation_claim` | `app.donation_claim_event` | 1:N | `claim_id` | CASCADE |
| `app.donation_resource` | `app.donation_allocation` | 1:N | `resource_id` | RESTRICT |
| `app.donation_claim` | `app.donation_allocation` | 1:N | `claim_id` | RESTRICT |
| `app.donation_need` | `app.donation_allocation` | 1:N | `need_id` | SET NULL |
| `app.donation_need` | `app.donation_match` | 1:N | `need_id` | CASCADE |
| `app.donation_resource` | `app.donation_match` | 1:N | `resource_id` | CASCADE |
| `app.donation_resource` | `app.donation_handover` | 1:N | `resource_id` | RESTRICT |
| `app.donation_claim` | `app.donation_handover` | 1:N | `claim_id` | RESTRICT |
| `app.donation_allocation` | `app.donation_handover` | 1:N | `allocation_id` | SET NULL |
| `app.app_user` | `app.donation_handover` | 1:N | `donor_user_id`, `receiver_user_id` | RESTRICT |
| `app.donation_handover` | `app.donation_handover_event` | 1:N | `handover_id` | CASCADE |
| `app.donation_handover` | `app.donation_impact_record` | 1:0..1 | `handover_id` (UQ) | CASCADE |
| `app.donation_impact_record` | `app.donation_impact_metric` | 1:N | `impact_record_id` | CASCADE |

Constraints:

- Resource quantity CHECK: `0 <= available_quantity <= total_quantity`.
- Need quantity CHECK: `0 <= quantity_fulfilled <= quantity_required`.
- Partial unique: one pending claim per `(resource_id, claimant_user_id)`.
- `UQ (need_id, resource_id)` on matches.

## 10. Shared cross-domain

| Parent | Child | Cardinality | FK column | On delete |
| --- | --- | --- | --- | --- |
| `app.app_user` | `app.saved_item` | 1:N | `user_id` | CASCADE |
| `app.product_listing` | `app.saved_item` | 1:N | `product_listing_id` | CASCADE |
| `app.reuse_listing` | `app.saved_item` | 1:N | `reuse_listing_id` | CASCADE |
| `app.app_user` | `app.review` | 1:N | `author_user_id`, `subject_user_id` | RESTRICT |
| `app.sales_order` | `app.review` | 1:N | `sales_order_id` | SET NULL |
| `app.reuse_transaction` | `app.review` | 1:N | `reuse_transaction_id` | SET NULL |
| `app.task` | `app.review` | 1:N | `task_id` | SET NULL |
| `app.donation_handover` | `app.review` | 1:N | `donation_handover_id` | SET NULL |
| `app.app_user` | `app.activity_record` | 1:N | `actor_user_id` | SET NULL |
| `app.app_user` | `app.moderation_record` | 1:N | `reporter_user_id`, `moderator_user_id` | SET NULL |
| `app.app_user` | `app.idempotency_key` | 1:N | `user_id` | CASCADE |

Constraints:

- `app.saved_item`: exactly one of product/reuse; partial uniques.
- `app.review`: exactly one context FK; unique `(author, COALESCE(contexts))`.

## 11. Polymorphic references (no FK)

These columns intentionally cannot use a standard foreign key. The API must
validate the pair, and the CHECK constraints limit the allowed type values.

| Table | Type column | Id column | Allowed types |
| --- | --- | --- | --- |
| `app.notification` | `entity_type` | `entity_id` | Documented set in API |
| `app.activity_record` | `entity_type` | `entity_id` | Any audited entity |
| `app.moderation_record` | `target_type` | `target_id` | user, listings, task, donation resource/need, review, organization |
| `app.item_transition` | `source_type`/`target_type` | `source_id`/`target_id` | product_listing/reuse_listing → reuse_listing/donation_resource |
| `app.bulk_operation_item` | `entity_type` | `entity_id` | product_listing, reuse_listing, donation_resource |

## 12. Referential-integrity rules enforced by the API

The schema cannot express these without triggers; they are contract rules:

1. A listing's `category_id` must belong to the listing's mode.
2. A `product_listing.section_id` must belong to the same store.
3. A `product_listing.seller_profile_id` must match the store's seller.
4. An `app.item_transition.target_id` must reference a record whose mode matches
   `target_mode`.
5. A review's context must be a completed interaction between author and subject.
6. A claim/allocation must not exceed `available_quantity` (requires row lock).
7. A reservation's holder must be the buyer who made the accepted offer.
8. Only the task owner may accept exactly one proposal; only the assigned solver
   may submit work.


## BE-DON-02 (2026-12-18)

Existing organization→need and need→allocation→handover references are reused. Need category/locality reference existing taxonomy; inherited category attributes are keyed by existing definition UUID. New event/document rows reference the same need UUID with restrictive deletion, preserving history. No payment relationship is introduced. [Details](BE_DON_02_VERIFICATION.md).


2026-12-18 BE-DON-06: need → sale-listing opportunity → exactly one TROVE product listing or RELAY listing, plus actual seller user; restrictive FKs preserve identities/history. Native need → donation_match → actual donation_resource remains separate. Neither relationship is a pledge/allocation/handover. No fabricated donation_resource proxy for sale inventory. [Contract](BE_DON_06_VERIFICATION.md).
