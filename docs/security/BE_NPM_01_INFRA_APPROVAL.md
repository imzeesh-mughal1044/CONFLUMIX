# BE-NPM-01 hosted infrastructure approval request

Prepared and approved 2026-12-05. **The two approved migrations were applied once through Supabase MCP** to project `ddjwwkhvtcmuwkjjukbk`. Hosted history assigned versions `20261205112533` (`seller_onboarding_draft`) and `20261205112610` (`seller_verification_storage`); repository filenames match. Server-only reviewer credentials and document retention were not approved or provisioned. No database reset, production data deletion, or application-auth configuration change occurred.

## Verified starting point

- MCP reports migrations `20261128000001` through `20261128000019` applied. `app.seller_onboarding_draft` does not exist. The seller, store, verification, asset, and section tables do exist.
- The existing `app.shop_section.uq_shop_section_order` is non-deferrable. Reordering all 30 occupied slots atomically needs the proposed deferrable replacement.
- There are no Storage buckets or Storage object policies. The project-level file limit is 50 MiB; the proposed bucket limit is 5 MiB.
- RLS is disabled on 70 `app` and 8 `ref` tables. Catalog grants show no `USAGE` or table access for `anon`, `authenticated`, or `service_role` on either schema. The runtime role inherits `conflumix_app` but cannot `CREATE` in `app`. No public views or public security-definer functions were found. The actual Data API exposed-schema setting and a client HTTP probe were not available in this inspection. Thus the advisory is not proof of external data exposure. No blanket RLS change is proposed.

## 1. Exact database migration to approve

Approved and applied repository file [`supabase/migrations/20261205112533_seller_onboarding_draft.sql`](../../supabase/migrations/20261205112533_seller_onboarding_draft.sql). Its SQL is:

```sql
CREATE TABLE app.seller_onboarding_draft (
    id                   uuid PRIMARY KEY DEFAULT gen_random_uuid(),
    user_id              uuid NOT NULL REFERENCES app.app_user(id) ON DELETE CASCADE,
    intent               text NOT NULL,
    current_step         smallint NOT NULL DEFAULT 0,
    data                 jsonb NOT NULL DEFAULT '{}'::jsonb,
    cnic_front_asset_id  uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    cnic_back_asset_id   uuid REFERENCES app.uploaded_asset(id) ON DELETE SET NULL,
    status               text NOT NULL DEFAULT 'draft',
    version              integer NOT NULL DEFAULT 1,
    created_at           timestamptz NOT NULL DEFAULT now(),
    updated_at           timestamptz NOT NULL DEFAULT now(),
    submitted_at         timestamptz,
    CONSTRAINT uq_seller_onboarding_draft_user UNIQUE (user_id),
    CONSTRAINT ck_seller_draft_intent CHECK (intent IN ('trove', 'reuse', 'both')),
    CONSTRAINT ck_seller_draft_step CHECK (current_step BETWEEN 0 AND 3),
    CONSTRAINT ck_seller_draft_data CHECK (jsonb_typeof(data) = 'object' AND length(data::text) <= 32768),
    CONSTRAINT ck_seller_draft_status CHECK (status IN ('draft', 'submitted')),
    CONSTRAINT ck_seller_draft_version CHECK (version > 0),
    CONSTRAINT ck_seller_draft_submitted CHECK ((status = 'submitted') = (submitted_at IS NOT NULL))
);
CREATE INDEX idx_seller_draft_front_asset ON app.seller_onboarding_draft (cnic_front_asset_id)
    WHERE cnic_front_asset_id IS NOT NULL;
CREATE INDEX idx_seller_draft_back_asset ON app.seller_onboarding_draft (cnic_back_asset_id)
    WHERE cnic_back_asset_id IS NOT NULL;
ALTER TABLE app.shop_section DROP CONSTRAINT uq_shop_section_order;
ALTER TABLE app.shop_section ADD CONSTRAINT uq_shop_section_order
    UNIQUE (store_id, sort_order) DEFERRABLE INITIALLY IMMEDIATE;
GRANT SELECT, INSERT, UPDATE ON app.seller_onboarding_draft TO conflumix_app;
REVOKE ALL ON app.seller_onboarding_draft FROM PUBLIC, anon, authenticated;
COMMENT ON TABLE app.seller_onboarding_draft IS
    'Private seller intent and allowlisted partial setup; no raw images, tokens or client authorization flags.';
```

This adds one private, one-row-per-user, versioned draft; it does not grant client Data API access or schema creation to the runtime login. The unique section order remains enforced, but a transaction may defer its check for a complete reorder. Deployment takes a short exclusive lock on `app.shop_section`; deploy during a maintenance window if that table is busy. Verify the 20th migration entry, table constraints/indexes/grants, and restricted API read/write with synthetic accounts. A rollback would require a reviewed follow-up migration, not deletion of a populated draft table. If the section constraint causes trouble, a follow-up migration can restore the original non-deferrable constraint after reconciling order values.

## 2. Private Storage proposal requiring approval

Create one private Supabase Storage bucket, `seller-verification`, with `public = false`, `file_size_limit = 5242880` (5 MiB), and `allowed_mime_types = ARRAY['image/jpeg','image/png','image/webp']`. Only synthetic images may be used for automated testing. Real CNIC images must never enter repository files, browser storage, logs, public URLs, or test fixtures.

Proposed object key: `<Supabase auth user UUID>/<random UUID>.<jpg|png|webp>`. The client obtains the auth UUID from its validated Supabase session; the API independently maps the JWT to `app.app_user` and validates the object owner, bucket, MIME, size, and intended document type before associating metadata. The random key prevents filename disclosure; the bucket is separate from future public branding media.

Approved and applied Storage SQL in [`supabase/migrations/20261205112610_seller_verification_storage.sql`](../../supabase/migrations/20261205112610_seller_verification_storage.sql):

```sql
INSERT INTO storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
VALUES ('seller-verification', 'seller-verification', false, 5242880,
        ARRAY['image/jpeg','image/png','image/webp'])
ON CONFLICT (id) DO NOTHING;

CREATE POLICY seller_verification_owner_insert ON storage.objects
FOR INSERT TO authenticated
WITH CHECK (
    bucket_id = 'seller-verification'
    AND (storage.foldername(name))[1] = (SELECT auth.uid()::text)
    AND name ~ ('^' || (SELECT auth.uid()::text) || '/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}[.](jpg|jpeg|png|webp)$')
);
CREATE POLICY seller_verification_owner_read ON storage.objects
FOR SELECT TO authenticated
USING (
    bucket_id = 'seller-verification'
    AND (storage.foldername(name))[1] = (SELECT auth.uid()::text)
);
```

No client UPDATE or DELETE policy is proposed. Replacement uses a fresh random key; old objects require privileged, audited cleanup after the metadata association has changed. Failed upload cleanup and retention need an approved operational policy before production use. Bucket MIME and size checks are outer limits; the API must also verify actual file signature, size, ownership, and non-public visibility. Supabase Storage policies control client access; private buckets do not themselves grant uploads. This proposal intentionally avoids public URLs and any broad read policy.

Minimum administrative dependency: a server-only Storage credential (never a `NEXT_PUBLIC_` variable) is needed for authorized private document retrieval and cleanup unless a narrower provider-supported credential is confirmed. The ASP.NET API must authenticate and authorize the admin reviewer using backend-held role data before generating a short-lived private signed URL. Provisioning that credential and the retention/cleanup policy require approval; this request does **not** authorize writing a secret into the repository or exposing it to the browser. Manual decisions must update verification records transactionally and must not be available to the seller. The runtime PostgreSQL role remains `conflumix_api_login`.

Storage rollback is not a blind bucket deletion: first stop uploads, inventory objects, retain or export legally required documents, remove policies in a reviewed migration, and delete the bucket only after approved data disposition. Verification should include unauthenticated denial, cross-user denial, owner upload/read, 5 MiB/MIME rejection, backend-only review access, and no public URL access.

## 3. Security finding and proposed action

Do **not** enable RLS on all private `app`/`ref` tables as a blanket response. This would block Npgsql runtime CRUD without matching policies and is not justified by the current grants. Keep those schemas unexposed to client roles and verify the Data API exposed-schema setting plus an unprivileged HTTP probe before any security-policy change. If that probe reveals access, stop seller document deployment and present a targeted remediation. The `pg_trgm`-in-`public` and leaked-password-protection advisories are separate security backlog items, not approvals to change auth or extensions in this group.

## Approval boundary

Approval was received for **(a)** the exact seller-draft migration and **(b)** the private bucket and two owner-scoped Storage policies. Both were applied once and verified: the runtime login can SELECT/INSERT/UPDATE the draft table while `anon` cannot SELECT; the section-order constraint is deferrable; the bucket is private with a 5 MiB limit and the three approved MIME types; both owner policies exist. **No approval or provisioning was received for (c)** server-only reviewer credentials or a retention/cleanup policy, so private admin document review and cleanup remain blocked. Synthetic-data tests and full seller workflow verification remain pending.
