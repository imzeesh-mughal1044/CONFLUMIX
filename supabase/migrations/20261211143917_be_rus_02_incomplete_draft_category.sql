-- An incomplete RELAY draft may have no category; publication requires exactly one.
alter table app.reuse_listing drop constraint ck_reuse_one_category;
alter table app.reuse_listing add constraint ck_reuse_one_category check
  ((status='draft' and num_nonnulls(category_id,custom_category_id)<=1)
   or (status<>'draft' and num_nonnulls(category_id,custom_category_id)=1));
