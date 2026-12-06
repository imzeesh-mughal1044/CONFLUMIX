-- BE-NPM-01: private identity-document storage; authenticated owners only.
-- Approval: docs/security/BE_NPM_01_INFRA_APPROVAL.md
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
