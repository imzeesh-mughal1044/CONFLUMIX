-- Correct the UUID filename shape used by browser uploads (8-4-4-4-12).
-- Owner-folder and bucket restrictions remain unchanged.
ALTER POLICY seller_verification_owner_insert ON storage.objects
WITH CHECK (
    bucket_id = 'seller-verification'
    AND (storage.foldername(name))[1] = (SELECT auth.uid()::text)
    AND name ~ ('^' || (SELECT auth.uid()::text) || '/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}[.](jpg|jpeg|png|webp)$')
);

ALTER POLICY seller_shop_media_owner_insert ON storage.objects
WITH CHECK (
    bucket_id = 'seller-shop-media'
    AND (storage.foldername(name))[1] = (SELECT auth.uid()::text)
    AND name ~ ('^' || (SELECT auth.uid()::text) || '/[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}[.](jpg|jpeg|png|webp)$')
);
