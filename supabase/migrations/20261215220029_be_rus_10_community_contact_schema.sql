-- BE-RUS-10: private, listing-specific community contact choices.
-- Existing professional and personal listing rows are unchanged.
CREATE TABLE app.reuse_community_contact (
  listing_id uuid PRIMARY KEY REFERENCES app.reuse_listing(id) ON DELETE CASCADE,
  phone text,
  whatsapp text,
  email text,
  consent_at timestamptz,
  updated_at timestamptz NOT NULL DEFAULT now(),
  CONSTRAINT ck_reuse_community_contact_lengths CHECK
    ((phone IS NULL OR length(phone) <= 20) AND
     (whatsapp IS NULL OR length(whatsapp) <= 20) AND
     (email IS NULL OR length(email) <= 254))
);
REVOKE ALL ON app.reuse_community_contact FROM PUBLIC, anon, authenticated, conflumix_app;
GRANT SELECT, INSERT, UPDATE, DELETE ON app.reuse_community_contact TO conflumix_api_login;
COMMENT ON TABLE app.reuse_community_contact IS
  'Private RELAY community contact preferences. Only the API may disclose selected methods for eligible active listings with explicit consent.';

ALTER TABLE app.reuse_listing
  ADD COLUMN community_region text,
  ADD COLUMN community_city text,
  ADD COLUMN community_area text;
ALTER TABLE app.reuse_listing ADD CONSTRAINT ck_reuse_community_location CHECK
  ((owner_user_id IS NOT NULL OR
      (community_region IS NULL AND community_city IS NULL AND community_area IS NULL)) AND
   (community_region IS NULL OR length(community_region) BETWEEN 2 AND 80) AND
   (community_city IS NULL OR length(community_city) BETWEEN 2 AND 80) AND
   (community_area IS NULL OR length(community_area) BETWEEN 2 AND 100));
CREATE INDEX idx_reuse_community_discovery ON app.reuse_listing
  (community_region, community_city, published_at DESC, id DESC)
  WHERE owner_user_id IS NOT NULL AND status='active';

-- The existing private product-media bucket also carries short community MP4 clips.
UPDATE storage.buckets SET allowed_mime_types =
  array['image/jpeg','image/png','image/webp','video/mp4']::text[]
WHERE id = 'product-media';
ALTER POLICY product_media_owner_insert ON storage.objects TO authenticated
  WITH CHECK (bucket_id='product-media'
    AND (storage.foldername(name))[1]=(select auth.uid())::text
    AND name ~ ('^'||(select auth.uid())::text||'/[0-9a-f-]{36}[.](jpg|jpeg|png|webp|mp4)$'));
