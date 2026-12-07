-- Hosted migration 20261207042923. BE-NPM-03 durable TROVE product drafts, typed attributes and private media.
alter table app.product_listing alter column category_id drop not null;
alter table app.product_listing
  add column custom_category_id uuid null,
  add constraint product_listing_custom_category_id_fkey foreign key (custom_category_id)
    references app.seller_custom_category(id) on delete restrict,
  add constraint ck_product_listing_one_category check (num_nonnulls(category_id, custom_category_id) = 1),
  add constraint uq_product_listing_owner unique (id, seller_profile_id, store_id);

create index ix_product_listing_owner_updated
  on app.product_listing (seller_profile_id, store_id, updated_at desc);
create index ix_product_listing_public
  on app.product_listing (status, published_at desc) where status = 'published';

create table app.product_attribute_value (
  id uuid primary key default gen_random_uuid(),
  listing_id uuid not null references app.product_listing(id) on delete cascade,
  standard_attribute_id uuid null references ref.category_attribute_definition(id) on delete restrict,
  custom_attribute_id uuid null references app.seller_custom_attribute_definition(id) on delete restrict,
  value jsonb not null,
  definition_key text not null,
  definition_label text not null,
  definition_type text not null check (definition_type in ('text','number','boolean','single_choice','multi_choice')),
  definition_unit text null,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  constraint ck_product_attribute_one_definition check (num_nonnulls(standard_attribute_id, custom_attribute_id) = 1)
);

create index ix_product_attribute_value_listing on app.product_attribute_value(listing_id);
create unique index uq_product_standard_attribute on app.product_attribute_value(listing_id, standard_attribute_id)
  where standard_attribute_id is not null;
create unique index uq_product_custom_attribute on app.product_attribute_value(listing_id, custom_attribute_id)
  where custom_attribute_id is not null;

alter table app.product_media
  add constraint uq_product_media_order unique (listing_id, sort_order);
create unique index if not exists uq_product_media_primary on app.product_media(listing_id) where is_primary;

insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
values ('product-media', 'product-media', false, 5242880,
        array['image/jpeg','image/png','image/webp']::text[])
on conflict (id) do update set public=false, file_size_limit=excluded.file_size_limit,
  allowed_mime_types=excluded.allowed_mime_types;

create policy product_media_owner_insert on storage.objects for insert to authenticated
with check (bucket_id='product-media'
  and (storage.foldername(name))[1]=(select auth.uid())::text
  and name ~ ('^'||(select auth.uid())::text||'/[0-9a-f-]{36}[.](jpg|jpeg|png|webp)$'));
create policy product_media_owner_read on storage.objects for select to authenticated
using (bucket_id='product-media' and (storage.foldername(name))[1]=(select auth.uid())::text);
create policy product_media_owner_delete on storage.objects for delete to authenticated
using (bucket_id='product-media' and (storage.foldername(name))[1]=(select auth.uid())::text);

revoke all on app.product_attribute_value from public, anon, authenticated;
grant select, insert, update, delete on app.product_attribute_value to conflumix_app;
revoke all on app.product_listing, app.product_media from public, anon, authenticated;
