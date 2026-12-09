-- BE-NPM-05 applied to project ddjwwkhvtcmuwkjjukbk on 2026-12-08.
-- Missing import values are NULL, never zero or a fabricated category.

alter table app.product_listing
  alter column price drop not null,
  alter column stock_quantity drop not null,
  alter column stock_quantity drop default;

alter table app.product_listing
  drop constraint ck_product_listing_one_category;

alter table app.product_listing
  add constraint ck_product_listing_category_choice
    check (num_nonnulls(category_id, custom_category_id) <= 1),
  add constraint ck_product_published_core
    check (status <> 'published' or
      (num_nonnulls(category_id, custom_category_id) = 1
       and price is not null and price > 0
       and stock_quantity is not null and stock_quantity >= 0));

alter table app.product_listing
  add column import_operation_id uuid references app.bulk_operation(id) on delete restrict,
  add column import_source_row integer,
  add constraint ck_product_import_source_pair
    check ((import_operation_id is null) = (import_source_row is null)
      and (import_source_row is null or import_source_row > 1));

create unique index uq_product_import_source
  on app.product_listing(import_operation_id, import_source_row)
  where import_operation_id is not null;
create index ix_product_import_store
  on app.product_listing(store_id, import_operation_id)
  where import_operation_id is not null;

-- Existing role grants and private-schema exposure remain unchanged.
revoke all on app.product_listing from public, anon, authenticated;
