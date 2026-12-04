# Entity-Relationship Diagrams

> **Status: REVIEW DRAFT.** Mermaid ER diagrams for the design in
> [`schema.sql`](./schema.sql). Entity names omit the schema prefix for Mermaid
> compatibility; every entity below lives in `app` unless noted. Relationship
> and delete-behavior detail is in [`RELATIONSHIPS.md`](./RELATIONSHIPS.md).

Mermaid renders these on GitHub and most Markdown viewers. If a renderer does
not support `erDiagram`, the relationship tables in
[`RELATIONSHIPS.md`](./RELATIONSHIPS.md) are the authoritative fallback.

---

## 1. Master overview

High-level domains and the shared identity spine. Mode internals are expanded in
the following diagrams.

```mermaid
erDiagram
    APP_USER ||--o| USER_PROFILE : has
    APP_USER ||--o| USER_SETTING : has
    APP_USER ||--o{ USER_ADDRESS : has
    APP_USER ||--o{ USER_ROLE : holds
    APP_USER ||--o{ NOTIFICATION : receives
    APP_USER ||--o| SELLER_PROFILE : may_become
    APP_USER ||--o{ ORGANIZATION_MEMBER : joins
    APP_USER ||--o{ ITEM : owns
    APP_USER ||--o{ TASK : owns
    APP_USER ||--o{ SAVED_ITEM : saves
    APP_USER ||--o{ ACTIVITY_RECORD : acts

    SELLER_PROFILE ||--o{ SELLER_PARTICIPATION : mode_state
    SELLER_PROFILE ||--o{ STORE : operates
    STORE ||--o{ SHOP_SECTION : has
    STORE ||--o{ PRODUCT_LISTING : sells
    SELLER_PROFILE ||--o{ REUSE_LISTING : sells
    STORE ||--o{ SALES_ORDER : receives

    ORGANIZATION ||--o{ ORGANIZATION_MEMBER : has
    ORGANIZATION ||--o{ DONATION_RESOURCE : sponsors
    ORGANIZATION ||--o{ DONATION_NEED : posts
    ORGANIZATION ||--o{ DONATION_CLAIM : represents

    ITEM ||--o{ ITEM_TRANSITION : history
    ITEM ||--o{ PRODUCT_LISTING : identifies
    ITEM ||--o{ REUSE_LISTING : identifies
    ITEM ||--o{ DONATION_RESOURCE : identifies

    TASK ||--o{ TASK_PROPOSAL : receives
    TASK ||--o| TASK_ASSIGNMENT : selects
    TASK_ASSIGNMENT ||--o{ TASK_SUBMISSION : produces
    TASK ||--o| TASK_COMPLETION : ends

    DONATION_RESOURCE ||--o{ DONATION_CLAIM : claimed_by
    DONATION_CLAIM ||--o{ DONATION_ALLOCATION : allocated
    DONATION_RESOURCE ||--o{ DONATION_HANDOVER : handed_over

    SALES_ORDER ||--o{ REVIEW : context
    REUSE_TRANSACTION ||--o{ REVIEW : context
    TASK ||--o{ REVIEW : context
    DONATION_HANDOVER ||--o{ REVIEW : context
```

---

## 2. Shared identity, account and seller onboarding

```mermaid
erDiagram
    AUTH_USERS ||--o| APP_USER : "auth_user_id (unique)"
    APP_USER ||--|| USER_PROFILE : "1:1"
    APP_USER ||--|| USER_SETTING : "1:1"
    APP_USER ||--o{ USER_ADDRESS : "1:N"
    APP_USER ||--o{ USER_ROLE : "N:M via role"
    REF_ROLE ||--o{ USER_ROLE : "assigned"
    APP_USER ||--o{ USER_STATUS_HISTORY : "status audit"
    APP_USER ||--o{ NOTIFICATION : "recipient"
    REF_NOTIFICATION_TYPE ||--o{ NOTIFICATION : "type"
    APP_USER ||--o{ NOTIFICATION_PREFERENCE : "prefs"
    REF_NOTIFICATION_TYPE ||--o{ NOTIFICATION_PREFERENCE : "type"
    APP_USER ||--o{ UPLOADED_ASSET : "owns"
    UPLOADED_ASSET ||--o| USER_PROFILE : "avatar"
    REF_LOCALITY ||--o{ USER_PROFILE : "locality"
    APP_USER ||--o{ VERIFICATION_REQUEST : "subject"
    APP_USER ||--o{ VERIFICATION_REQUEST : "reviewer"
    VERIFICATION_REQUEST ||--o{ VERIFICATION_DOCUMENT : "documents"
    UPLOADED_ASSET ||--o{ VERIFICATION_DOCUMENT : "asset"
    ORGANIZATION ||--o{ VERIFICATION_REQUEST : "organization"

    APP_USER ||--o| SELLER_PROFILE : "one seller identity"
    SELLER_PROFILE ||--o{ SELLER_PARTICIPATION : "trove/reuse rows"
    SELLER_PROFILE ||--o{ STORE : "stores"
    STORE ||--o{ SHOP_SECTION : "flat max 30"
```

Notes:

- `auth_user_id` is nullable and `ON DELETE SET NULL`; email is not a key.
- Both-mode onboarding = two `seller_participation` rows; TROVE first, RELAY
  interest recorded separately via `reuse_interest_at`.

---

## 3. TROVE (new products)

```mermaid
erDiagram
    STORE ||--o{ PRODUCT_LISTING : "sells"
    SELLER_PROFILE ||--o{ PRODUCT_LISTING : "seller"
    REF_CATEGORY ||--o{ PRODUCT_LISTING : "category"
    REF_LOCALITY ||--o{ PRODUCT_LISTING : "locality"
    SHOP_SECTION ||--o{ PRODUCT_LISTING : "optional section"
    ITEM ||--o{ PRODUCT_LISTING : "identity"

    PRODUCT_LISTING ||--o{ PRODUCT_MEDIA : "media"
    UPLOADED_ASSET ||--o{ PRODUCT_MEDIA : "asset"
    PRODUCT_LISTING ||--o{ LISTING_VARIANT : "variants"
    PRODUCT_LISTING ||--o{ PROMOTION_SCOPE : "scoped"
    REF_CATEGORY ||--o{ PROMOTION_SCOPE : "scoped"
    STORE ||--o{ PROMOTION : "runs"
    PROMOTION ||--o{ PROMOTION_SCOPE : "targets"

    APP_USER ||--o{ CART : "buyer"
    CART ||--o{ CART_ITEM : "lines"
    PRODUCT_LISTING ||--o{ CART_ITEM : "line"
    LISTING_VARIANT ||--o{ CART_ITEM : "optional"

    APP_USER ||--o{ SALES_ORDER : "buyer"
    SELLER_PROFILE ||--o{ SALES_ORDER : "seller"
    STORE ||--o{ SALES_ORDER : "store"
    SALES_ORDER ||--o{ SALES_ORDER_ITEM : "snapshot lines"
    PRODUCT_LISTING ||--o{ SALES_ORDER_ITEM : "listing (SET NULL)"
    LISTING_VARIANT ||--o{ SALES_ORDER_ITEM : "variant (SET NULL)"
    SALES_ORDER ||--o{ SALES_ORDER_STATUS_HISTORY : "audit"
    SALES_ORDER ||--o| ORDER_CANCELLATION : "cancel"
    SALES_ORDER ||--o{ RETURN_REQUEST : "returns"
    SALES_ORDER_ITEM ||--o{ RETURN_REQUEST : "item"
    REF_RETURN_REASON ||--o{ RETURN_REQUEST : "reason"

    APP_USER ||--o{ BULK_OPERATION : "actor"
    STORE ||--o{ BULK_OPERATION : "store"
    BULK_OPERATION ||--o{ BULK_OPERATION_ITEM : "records"
    APP_USER ||--o{ PURCHASE_REQUIREMENT : "buyer"
    REF_CATEGORY ||--o{ PURCHASE_REQUIREMENT : "category"
```

Notes:

- `promotion_scope` targets exactly one product or category.
- `sales_order_item` is an immutable snapshot; `listing_id`/`variant_id` may
  become null without losing history.
- Multi-seller checkout is not supported: one order belongs to one store/seller.

---

## 4. RELAY (pre-owned)

```mermaid
erDiagram
    SELLER_PROFILE ||--o{ REUSE_LISTING : "sells"
    REF_CATEGORY ||--o{ REUSE_LISTING : "category"
    REF_LOCALITY ||--o{ REUSE_LISTING : "locality"
    ITEM ||--o{ REUSE_LISTING : "identity"
    REUSE_LISTING ||--o{ REUSE_MEDIA : "media"
    UPLOADED_ASSET ||--o{ REUSE_MEDIA : "asset"
    REUSE_LISTING ||--o{ REUSE_REPAIR_DISCLOSURE : "repairs"
    REUSE_LISTING ||--o{ REUSE_PRICE_HISTORY : "price changes"

    REUSE_LISTING ||--o{ REUSE_NEGOTIATION : "threads"
    APP_USER ||--o{ REUSE_NEGOTIATION : "buyer"
    APP_USER ||--o{ REUSE_NEGOTIATION : "seller"
    REUSE_NEGOTIATION ||--o{ REUSE_OFFER : "offers"
    APP_USER ||--o{ REUSE_OFFER : "actor"

    REUSE_LISTING ||--o{ REUSE_RESERVATION : "reserved"
    REUSE_OFFER ||--o| REUSE_RESERVATION : "accepted_offer"

    REUSE_LISTING ||--o{ REUSE_TRANSACTION : "transactions"
    REUSE_RESERVATION ||--o| REUSE_TRANSACTION : "reservation"
    REUSE_OFFER ||--o| REUSE_TRANSACTION : "agreed_offer"
    APP_USER ||--o{ REUSE_TRANSACTION : "buyer"
    APP_USER ||--o{ REUSE_TRANSACTION : "seller"

    REUSE_TRANSACTION ||--o| REUSE_INSPECTION : "inspection"
    REUSE_INSPECTION ||--o{ REUSE_INSPECTION_ITEM : "checklist"
    REF_CATEGORY ||--o{ REUSE_INSPECTION : "template"

    REUSE_TRANSACTION ||--o| REUSE_HANDOVER : "handover"
    REUSE_HANDOVER ||--o{ REUSE_HANDOVER_EVENT : "audit"
```

Notes:

- Negotiation, reservation, transaction/purchase, inspection and handover are
  separate records and states.
- Partial uniques prevent duplicate open negotiations, multiple pending offers
  and conflicting active reservations.

---

## 5. FORGE (tasks and skills)

```mermaid
erDiagram
    APP_USER ||--o{ TASK : "owner"
    REF_CATEGORY ||--o{ TASK : "category"
    REF_LOCALITY ||--o{ TASK : "locality"
    TASK ||--o{ TASK_SKILL : "requires"
    REF_SKILL ||--o{ TASK_SKILL : "skill"

    TASK ||--o{ TASK_PROPOSAL : "receives"
    APP_USER ||--o{ TASK_PROPOSAL : "solver"

    TASK ||--o| TASK_ASSIGNMENT : "selects one"
    TASK_PROPOSAL ||--o| TASK_ASSIGNMENT : "selected"
    APP_USER ||--o{ TASK_ASSIGNMENT : "owner"
    APP_USER ||--o{ TASK_ASSIGNMENT : "solver"

    TASK ||--o{ TASK_SUBMISSION : "versions"
    TASK_ASSIGNMENT ||--o{ TASK_SUBMISSION : "from"
    APP_USER ||--o{ TASK_SUBMISSION : "submitter"
    TASK ||--o{ TASK_REVISION : "revisions"
    TASK_SUBMISSION ||--o{ TASK_REVISION : "target"
    APP_USER ||--o{ TASK_REVISION : "requester"

    TASK ||--o{ TASK_ACTIVITY : "activity"
    TASK ||--o| TASK_COMPLETION : "completion"
    TASK_ASSIGNMENT ||--o| TASK_COMPLETION : "completion"
```

Notes:

- One assignment per task and per proposal; selection is manual.
- Submissions are versioned; no file upload — `links[]` only.
- `task_completion.outcome` can be `completed`, `cancelled` or `disputed`.

---

## 6. HAVEN (donations and impact)

```mermaid
erDiagram
    APP_USER ||--o{ DONATION_RESOURCE : "donor"
    ORGANIZATION ||--o{ DONATION_RESOURCE : "sponsor"
    REF_CATEGORY ||--o{ DONATION_RESOURCE : "category"
    REF_LOCALITY ||--o{ DONATION_RESOURCE : "locality"
    ITEM ||--o{ DONATION_RESOURCE : "identity"
    DONATION_RESOURCE ||--o{ DONATION_MEDIA : "media"
    UPLOADED_ASSET ||--o{ DONATION_MEDIA : "asset"

    APP_USER ||--o{ DONATION_NEED : "requester"
    ORGANIZATION ||--o{ DONATION_NEED : "organization"
    REF_CATEGORY ||--o{ DONATION_NEED : "category"
    REF_LOCALITY ||--o{ DONATION_NEED : "locality"

    DONATION_RESOURCE ||--o{ DONATION_CLAIM : "claims"
    APP_USER ||--o{ DONATION_CLAIM : "claimant"
    ORGANIZATION ||--o{ DONATION_CLAIM : "organization"
    DONATION_CLAIM ||--o{ DONATION_CLAIM_EVENT : "audit"

    DONATION_RESOURCE ||--o{ DONATION_ALLOCATION : "allocations"
    DONATION_CLAIM ||--o{ DONATION_ALLOCATION : "for_claim"
    DONATION_NEED ||--o{ DONATION_ALLOCATION : "for_need"

    DONATION_NEED ||--o{ DONATION_MATCH : "matched"
    DONATION_RESOURCE ||--o{ DONATION_MATCH : "matched"

    DONATION_RESOURCE ||--o{ DONATION_HANDOVER : "handovers"
    DONATION_CLAIM ||--o{ DONATION_HANDOVER : "claim"
    DONATION_ALLOCATION ||--o{ DONATION_HANDOVER : "allocation"
    APP_USER ||--o{ DONATION_HANDOVER : "donor"
    APP_USER ||--o{ DONATION_HANDOVER : "receiver"
    DONATION_HANDOVER ||--o{ DONATION_HANDOVER_EVENT : "audit"

    DONATION_HANDOVER ||--o| DONATION_IMPACT_RECORD : "impact"
    DONATION_IMPACT_RECORD ||--o{ DONATION_IMPACT_METRIC : "metrics"
```

Notes:

- Need states `proposed → approved → matched → allocated → fulfilled` are
  distinct; approval is not fulfilment.
- `donation_allocation` requires the API to decrement `available_quantity`
  under a row lock in the same transaction.
- Impact metrics distinguish `recorded` from `estimated`.

---

## 7. Cross-mode item lifecycle

```mermaid
erDiagram
    APP_USER ||--o{ ITEM : "owner"
    ITEM ||--o{ ITEM_TRANSITION : "sequence"
    APP_USER ||--o{ ITEM_TRANSITION : "actor"

    ITEM ||--o{ PRODUCT_LISTING : "trove"
    ITEM ||--o{ REUSE_LISTING : "reuse"
    ITEM ||--o{ DONATION_RESOURCE : "haven"

    PRODUCT_LISTING ||--o{ ITEM_TRANSITION : "source (polymorphic)"
    REUSE_LISTING ||--o{ ITEM_TRANSITION : "source/target (polymorphic)"
    DONATION_RESOURCE ||--o{ ITEM_TRANSITION : "target (polymorphic)"
```

Allowed transition graph:

```text
TROVE product_listing ──► RELAY reuse_listing ──► HAVEN donation_resource
        │                                              ▲
        └──────────────────────────────────────────────┘
```

- `trove→reuse`, `trove→haven`, `reuse→haven` only.
- FORGE tasks are not items and never appear here.
- One open/confirmed outgoing transition per source record (partial unique).
- `source_id`/`target_id` are polymorphic; the API validates type/mode pairing.

---

## 8. Shared cross-domain

```mermaid
erDiagram
    APP_USER ||--o{ SAVED_ITEM : "saves"
    PRODUCT_LISTING ||--o{ SAVED_ITEM : "product"
    REUSE_LISTING ||--o{ SAVED_ITEM : "reuse"

    APP_USER ||--o{ REVIEW : "author"
    APP_USER ||--o{ REVIEW : "subject"
    SALES_ORDER ||--o{ REVIEW : "context"
    REUSE_TRANSACTION ||--o{ REVIEW : "context"
    TASK ||--o{ REVIEW : "context"
    DONATION_HANDOVER ||--o{ REVIEW : "context"

    APP_USER ||--o{ ACTIVITY_RECORD : "actor"
    APP_USER ||--o{ MODERATION_RECORD : "reporter"
    APP_USER ||--o{ MODERATION_RECORD : "moderator"
    APP_USER ||--o{ IDEMPOTENCY_KEY : "request"
```

Notes:

- `saved_item` and `review` use exactly-one-context CHECKs; the non-selected
  context columns are null.
- `activity_record` is append-only; no FK to a single entity type.
- `moderation_record.target_type` is constrained but the target id is
  API-validated.
