-- BE-RUS-02: reuse the existing private RELAY listing and media tables.
alter table app.reuse_listing alter column category_id drop not null;
alter table app.reuse_listing add column custom_category_id uuid references app.seller_custom_category(id) on delete restrict;
alter table app.reuse_listing add column handover_methods text[] not null default '{}';
alter table app.reuse_listing add constraint ck_reuse_one_category check (num_nonnulls(category_id,custom_category_id)=1);
create index idx_reuse_owner_updated on app.reuse_listing(seller_profile_id,updated_at desc,id desc);
create unique index uq_reuse_media_order on app.reuse_media(listing_id,sort_order);
comment on column app.reuse_listing.custom_category_id is 'Seller-owned RELAY category; API verifies active configuration ownership.';
comment on column app.reuse_listing.handover_methods is 'Seller-declared handover options, separate from later transaction logistics.';
