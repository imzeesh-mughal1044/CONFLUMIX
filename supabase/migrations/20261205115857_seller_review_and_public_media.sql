-- Approved and applied 2026-12-05 through Supabase MCP to project ddjwwkhvtcmuwkjjukbk.
-- Append-only seller verification review history for BE-NPM-01.
CREATE TABLE app.seller_verification_review_event (
    id bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    request_id uuid NOT NULL REFERENCES app.verification_request(id) ON DELETE RESTRICT,
    reviewer_user_id uuid NOT NULL REFERENCES app.app_user(id) ON DELETE RESTRICT,
    previous_status text NOT NULL,
    new_status text NOT NULL,
    reason text NOT NULL,
    created_at timestamptz NOT NULL DEFAULT now(),
    CONSTRAINT ck_seller_review_previous CHECK (previous_status IN ('pending', 'under_review', 'requires_changes')),
    CONSTRAINT ck_seller_review_new CHECK (new_status IN ('approved', 'rejected', 'requires_changes')),
    CONSTRAINT ck_seller_review_reason CHECK (length(btrim(reason)) BETWEEN 1 AND 2000)
);
CREATE INDEX idx_seller_review_event_request ON app.seller_verification_review_event (request_id, created_at);
CREATE INDEX idx_seller_review_event_reviewer ON app.seller_verification_review_event (reviewer_user_id);
GRANT SELECT, INSERT ON app.seller_verification_review_event TO conflumix_app;

-- Separate public shop branding from private identity evidence.
INSERT INTO storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
VALUES ('seller-shop-media', 'seller-shop-media', true, 5242880,
        ARRAY['image/jpeg','image/png','image/webp'])
ON CONFLICT (id) DO NOTHING;
CREATE POLICY seller_shop_media_owner_insert ON storage.objects
FOR INSERT TO authenticated
WITH CHECK (
    bucket_id = 'seller-shop-media'
    AND (storage.foldername(name))[1] = (SELECT auth.uid()::text)
    AND name ~ ('^' || (SELECT auth.uid()::text) || '/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}[.](jpg|jpeg|png|webp)$')
);
CREATE POLICY seller_shop_media_owner_delete ON storage.objects
FOR DELETE TO authenticated
USING (
    bucket_id = 'seller-shop-media'
    AND (storage.foldername(name))[1] = (SELECT auth.uid()::text)
);
