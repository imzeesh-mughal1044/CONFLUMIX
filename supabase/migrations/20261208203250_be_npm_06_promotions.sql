-- BE-NPM-06: preserve base prices; promotion scope is constrained to its store.
alter table app.promotion add column if not exists version integer not null default 1;
alter table app.promotion add constraint ck_promotion_version check (version > 0);

alter table app.promotion_scope add column if not exists store_id uuid;
update app.promotion_scope scope set store_id = promotion.store_id
from app.promotion promotion where promotion.id = scope.promotion_id and scope.store_id is null;
alter table app.promotion_scope alter column store_id set not null;

alter table app.promotion add constraint uq_promotion_id_store unique (id, store_id);
alter table app.product_listing add constraint uq_product_listing_id_store unique (id, store_id);
alter table app.promotion_scope add constraint fk_promotion_scope_store_promotion
    foreign key (promotion_id, store_id) references app.promotion(id, store_id) on delete cascade;
alter table app.promotion_scope add constraint fk_promotion_scope_store_product
    foreign key (product_listing_id, store_id) references app.product_listing(id, store_id) on delete cascade;

create table app.promotion_event (
    id uuid primary key default gen_random_uuid(),
    promotion_id uuid not null references app.promotion(id) on delete restrict,
    store_id uuid not null references app.store(id) on delete restrict,
    actor_user_id uuid not null references app.app_user(id) on delete restrict,
    action text not null check (action in ('created', 'updated', 'cancelled')),
    before_state jsonb,
    after_state jsonb not null,
    created_at timestamptz not null default now(),
    constraint fk_promotion_event_store foreign key (promotion_id, store_id)
        references app.promotion(id, store_id) on delete restrict
);
create index ix_promotion_event_store_time on app.promotion_event(store_id, created_at desc, id desc);
create index ix_promotion_scope_store_product on app.promotion_scope(store_id, product_listing_id) where product_listing_id is not null;
create index ix_promotion_scope_store_category on app.promotion_scope(store_id, category_id) where category_id is not null;
create index ix_promotion_store_schedule on app.promotion(store_id, enabled, start_date, end_date);

revoke all on app.promotion_event from public, anon, authenticated;
grant select, insert on app.promotion_event to conflumix_app;
revoke delete on app.promotion from conflumix_app;

-- Product edits and bulk price changes cannot make an enabled promotion invalid
-- or introduce stacking through a category/status change.
create function app.validate_promotion_product_change() returns trigger
language plpgsql as $$
begin
    if new.status = 'published' and (new.price is distinct from old.price
        or new.category_id is distinct from old.category_id
        or new.status is distinct from old.status) then
        perform pg_advisory_xact_lock(hashtextextended(new.store_id::text, 0));
        if exists (
            select 1 from app.promotion promotion
            join app.promotion_scope scope on scope.promotion_id=promotion.id and scope.store_id=promotion.store_id
            where promotion.store_id=new.store_id and promotion.enabled
              and promotion.end_date >= (now() at time zone 'Asia/Karachi')::date
              and promotion.discount_type='fixed' and promotion.discount_value >= new.price
              and (scope.product_listing_id=new.id or scope.category_id=new.category_id)
        ) then
            raise exception 'A product price is incompatible with an enabled fixed promotion' using errcode='P2006';
        end if;
        if exists (
            with applicable as (
                select distinct promotion.id,promotion.start_date,promotion.end_date
                from app.promotion promotion
                join app.promotion_scope scope on scope.promotion_id=promotion.id and scope.store_id=promotion.store_id
                where promotion.store_id=new.store_id and promotion.enabled
                  and promotion.end_date >= (now() at time zone 'Asia/Karachi')::date
                  and (scope.product_listing_id=new.id or scope.category_id=new.category_id)
            )
            select 1 from applicable first join applicable second on first.id < second.id
            where first.start_date <= second.end_date and first.end_date >= second.start_date
        ) then
            raise exception 'A product category change would overlap enabled promotions' using errcode='P2006';
        end if;
    end if;
    return new;
end;
$$;
create trigger trg_validate_promotion_product_change
before update of price,category_id,status on app.product_listing
for each row execute function app.validate_promotion_product_change();
