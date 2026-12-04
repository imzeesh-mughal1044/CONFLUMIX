# State Transitions

> **Status: REVIEW DRAFT.** Lifecycle state machines implied by the `CHECK`
> constraints in [`schema.sql`](./schema.sql). The database constrains which
> values are *allowed*; it does not constrain which *transitions* are legal.
> The API must enforce the transition graph below inside a transaction, and the
> values here must match the DDL.

Legend: `→` allowed transition; `(start)` initial value; `[terminal]` no normal
forward transition. Side records (history/events) are written on each change.

---

## 1. Account and onboarding

### `app.app_user.status`

```text
(start) pending ──► active ──► suspended ──► active
                      │             │
                      └──► deleted ◄┘
```

| From | To | Actor | Notes |
| --- | --- | --- | --- |
| pending | active | system | Requires `auth_user_id` (CHECK) |
| active | suspended | admin | Reason recorded |
| suspended | active | admin | Reinstatement |
| active/suspended | deleted | user/admin | Soft state; history retained |

Every change writes `app.user_status_history`.

### `app.seller_profile.identity_status`

```text
(start) not_submitted ──► profile_complete ──► pending_review ──► accepted
                                   │                    │
                                   └──────► requires_changes ◄──┘
                                                    │
                                                    ▼
                                                 rejected
```

Verification is manual/simulated. `accepted` never implies legal certification.

### `app.seller_participation.status`

```text
(start) interested ──► onboarding ──► active ──► suspended ──► active
                           │            │
                           └──► withdrawn ◄── suspended
```

- Both-mode intent creates two rows. TROVE onboarding completes first; RELAY
  interest is recorded in `reuse_interest_at` and completed separately.
- `verification_status`: `unverified → basic_verified_citizen →
  local_business_verified`, or `→ rejected`.

### `app.store.status`

```text
(start) draft ──► active ──► suspended ──► active
          │          │            │
          └──────────┴────────────┴──► closed [terminal]
```

One non-closed store per seller per mode (partial unique).

### `app.verification_request.status`

```text
(start) pending ──► under_review ──► approved [terminal]
                        │  ├──────► rejected [terminal]
                        │  └──────► requires_changes ──► under_review
                        └─────────► cancelled [terminal]
```

### `app.organization.verification_status`

```text
(start) unverified ──► pending ──► verified ──► suspended ──► verified
                          │            │
                          └──► rejected └──► rejected
```

---

## 2. TROVE

### `app.product_listing.status`

```text
(start) draft ──► published ──► deactivated ──► published
                     │  │            │
                     │  └──► sold_out ─┘
                     └──────────► archived [terminal]
```

| From | To | Notes |
| --- | --- | --- |
| draft | published | Sets `published_at` |
| published | deactivated | Temporarily hidden |
| deactivated | published | Re-publish |
| published | sold_out | Stock reaches zero (API/derived) |
| sold_out | published | Restock |
| any | archived | Retained for history |

### `app.sales_order.status`

```text
(start) pending ──► confirmed ──► processing ──► completed [terminal]
   │         │            │            │
   │         └──► cancelled [terminal] ┘
   │
   └──► return_requested ──► return_approved ──► returned [terminal]
                 │                 │
                 └──► return_rejected [terminal]
```

- `payment_state` is independent: `not_collected` / `demo_selection_only`.
- Cancellation writes `app.order_cancellation`; returns write
  `app.return_request` per item.
- Every change writes `app.sales_order_status_history`.

### `app.return_request.status`

```text
(start) requested ──► approved ──► completed [terminal]
              │           │
              ├──► rejected [terminal]
              └──► cancelled [terminal]
```

### `app.bulk_operation.status`

```text
(start) prepared ──► preview_ready ──► executing ──► completed [terminal]
                          │                │  └──► partially_failed [terminal]
                          │                └─────► failed [terminal]
                          └──► cancelled [terminal]
```

Per-item `outcome`: `pending → applied | skipped | failed`, or `restored` after a
verified rollback.

`operation_type` ∈ `import, set_price, set_quantity, deactivate, archive,
export, rollback`.

---

## 3. RELAY

### `app.reuse_listing.status`

```text
(start) draft ──► active ──► reserved ──► sold [terminal]
                    │           │
                    ├──► expired ┘
                    ├──► removed [terminal]
                    └──► transitioned [terminal]  (cross-mode move)
```

`availability` is independent: `available | temporarily_unavailable |
unavailable`.

### `app.reuse_negotiation.status`

```text
(start) open ──► accepted ──► (reservation/transaction)
          │
          ├──► rejected [terminal]
          ├──► withdrawn [terminal]
          ├──► expired [terminal]
          └──► cancelled [terminal]
```

One open thread per `(listing, buyer)`.

### `app.reuse_offer.status`

```text
(start) pending ──► accepted ──► (creates reservation)
             │
             ├──► rejected [terminal]
             ├──► countered [terminal]   (a new offer is created)
             ├──► withdrawn [terminal]
             └──► expired [terminal]
```

One pending offer per negotiation. Acceptance is the trigger for reservation
creation, not for purchase.

### `app.reuse_reservation.status`

```text
(start) active ──► completed [terminal]
           ├──────► expired [terminal]   (expires_at passed)
           ├──────► cancelled [terminal]
           └──────► released [terminal]
```

One active reservation per listing. `expires_at > created_at`.

### `app.reuse_transaction.status`

```text
(start) pending ──► agreed ──► purchased ──► handover_scheduled ──► completed
   │                   │            │                │                 [terminal]
   ├──► cancelled      └────────────┴────────────────┴──► failed
   └──► failed
```

Agreement, purchase and handover are separate; `completed` requires the handover
to be completed. `payment_state` is simulated.

### `app.reuse_inspection.status`

```text
(start) pending ──► in_progress ──► completed [terminal]
   │                     │
   └─────────────────────┴──► waived [terminal]
```

### `app.reuse_handover.status`

```text
(start) pending_scheduling ──► time_proposed ──► time_confirmed ──► ready
                                    │                 │              │
                                    │                 │              ▼
                                    │                 │      awaiting_confirmation
                                    │                 │              │
                                    │                 │              ├──► completed [terminal]
                                    │                 │              └──► issue_reported [terminal]
                                    └─────────────────┴──────────────────► cancelled [terminal]
```

`completed` is distinct from reservation, purchase and inspection.

---

## 4. FORGE

### `app.task.status`

```text
(start) draft ──► published ──► receiving_proposals ──► under_review
                      │                │                    │
                      │                │                    ▼
                      │                │             solver_selected
                      │                │                    │
                      │                │                    ▼
                      │                │               in_progress
                      │                │                    │
                      │                │                    ▼
                      │                │                submitted ──► revision ──► submitted
                      │                │                    │
                      │                │                    ▼
                      │                │                completed [terminal]
                      │                │
                      ├────────────────┴──► closed [terminal]
                      ├───────────────────► cancelled [terminal]
                      ├───────────────────► expired [terminal]
                      └───────────────────► disputed ──► completed / cancelled
```

Selection is manual and chooses exactly one proposal.

### `app.task_proposal.status`

```text
(start) draft ──► pending ──► accepted ──► completed
            │         │
            │         ├──► rejected [terminal]
            │         └──► withdrawn [terminal]
            └──► withdrawn [terminal]
```

One open (`pending`/`accepted`) proposal per solver per task.

### `app.task_assignment.status`

```text
(start) active ──► completed [terminal]
           ├──────► cancelled [terminal]
           └──────► disputed ──► completed / cancelled
```

### `app.task_submission.status`

```text
(start) submitted ──► revision_requested ──► (new submission)
             │
             ├──► accepted [terminal]
             └──► superseded [terminal]
```

Submissions are versioned `(task_id, version)`.

### `app.task_completion.outcome`

```text
completed | cancelled | disputed
```

One completion per task and per assignment.

---

## 5. HAVEN

### `app.donation_resource.status`

```text
(start) draft ──► pending_review ──► active ──► claim_requested ──► reserved
                        │              │                              │
                        │              │                              ▼
                        │              │                    handover_completed [terminal]
                        │              ├──► archived [terminal]
                        │              └──► cancelled [terminal]
                        └──► rejected [terminal]
```

`availability` is independent: `available | limited | unavailable`.

### `app.donation_need.status`

```text
(start) proposed ──► approved ──► matched ──► allocated ──► fulfilled [terminal]
            │            │            │            │
            │            │            └────────────┴──► closed [terminal]
            └──► rejected [terminal]
```

`approved` is not `fulfilled`; `matched` is a suggestion, not an allocation.

> **Not modeled:** HAVEN *sponsorship* and *sale-based contribution* are
> conceptual in project guidance but undefined in the PRD. There is no
> `sponsored` state or sponsorship table in this draft. See DB-DEC-025. Do not
> present sponsorship as implemented.

### `app.donation_claim.status`

```text
(start) pending ──► approved ──► completed [terminal]
            │           │
            ├──► rejected [terminal]
            ├──► withdrawn [terminal]
            └──► cancelled [terminal]
```

One pending claim per user per resource.

### `app.donation_allocation.status`

```text
(start) reserved ──► handed_over [terminal]
             └─────► cancelled [terminal]
```

Quantity is decremented from `available_quantity` under a row lock.

### `app.donation_handover.status`

```text
(start) pending_scheduling ──► time_proposed ──► time_confirmed ──► ready
                                    │                 │              │
                                    │                 │              ▼
                                    │                 │      awaiting_confirmation
                                    │                 │              │
                                    │                 │              ├──► completed [terminal]
                                    │                 │              └──► issue_reported [terminal]
                                    └─────────────────┴──────────────────► cancelled [terminal]
```

`confirmation_method`: `none → code | qr`; only the hash is stored.

### `app.donation_impact_metric.metric_kind`

`recorded | estimated` — `estimated` requires `assumptions` (CHECK).

---

## 6. Cross-mode item transitions

### `app.item.current_state` / `app.item_transition.status`

```text
item:       active ──► transitioned ──► active (in new mode)
transition: pending ──► confirmed [terminal]
                ├─────► cancelled [terminal]
                └─────► failed [terminal]
```

Allowed transitions (CHECKs): `trove→reuse`, `trove→haven`, `reuse→haven`.

Rules:

1. One open/confirmed outgoing transition per source record (partial unique).
2. Transition, destination creation and source availability update happen in
   one transaction.
3. `provenance_snapshot` records the source facts at transition time.
4. FORGE tasks never participate.

---

## 7. Shared records

### `app.review.status`

```text
(start) pending ──► published ──► hidden ──► published
                        │            │
                        └──► removed └──► removed [terminal]
```

Eligibility (completed interaction, not self, one per context) is API-enforced.

### `app.moderation_record.status`

```text
(start) open ──► under_review ──► resolved [terminal]
                     │
                     └──► dismissed [terminal]
```

### `app.notification`

No status; `read_at` is set once. Unread = `read_at IS NULL`.

---

## 8. Transition enforcement contract

For every transition the API must, in one transaction:

1. Re-read the row `FOR UPDATE` (or check `version`).
2. Verify the current state permits the requested target.
3. Verify the actor is authorized for that transition.
4. Apply the state change and any side records (history/event).
5. Enforce side effects (reservation on offer acceptance, quantity decrement on
   allocation, assignment on selection, destination creation on transition).
6. Write `app.activity_record` for privileged/irreversible actions.
7. Commit; on conflict return `409` with the current state.

The state values in this document are the source of truth for UI labels and API
validation; if a new state is approved, update the `CHECK`, this document and
the API together in one migration.
