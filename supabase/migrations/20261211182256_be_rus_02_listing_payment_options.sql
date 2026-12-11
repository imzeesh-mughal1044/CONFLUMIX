-- Seller-declared payment options only. Checkout and payment capture remain separate workflows.
alter table app.reuse_listing
  add column payment_methods text[] not null default '{}';

alter table app.reuse_listing
  add constraint reuse_listing_payment_methods_allowed
  check (payment_methods <@ array['cod','safepay']::text[]);

comment on column app.reuse_listing.payment_methods is
  'Seller-declared checkout choices; does not record a payment or an order.';
