do $test$
declare
  v_seller uuid;
  v_store uuid;
  v_configuration uuid;
  v_category uuid;
  v_attribute uuid;
  v_custom_category uuid := gen_random_uuid();
  v_custom_attribute uuid := gen_random_uuid();
  v_before_configuration bigint;
  v_before_category_selection bigint;
  v_before_attribute_selection bigint;
  v_before_custom_category bigint;
  v_before_custom_attribute bigint;
begin
  select count(*) into v_before_configuration from app.seller_category_configuration;
  select count(*) into v_before_category_selection from app.seller_category_selection;
  select count(*) into v_before_attribute_selection from app.seller_attribute_selection;
  select count(*) into v_before_custom_category from app.seller_custom_category;
  select count(*) into v_before_custom_attribute from app.seller_custom_attribute_definition;

  -- An exception caught by the outer block rolls back this inner subtransaction,
  -- leaving no smoke-test records in the hosted database.
  begin
  select seller_profile_id, id into strict v_seller, v_store
  from app.store where mode = 'trove' order by created_at limit 1;

  select id into strict v_category
  from ref.category where mode = 'trove' and is_active order by sort_order, id limit 1;

  select attribute.id into v_attribute
  from ref.category_attribute_definition attribute
  join ref.category category on category.id = attribute.category_id
  where category.mode = 'trove' and category.is_active and attribute.is_active
  order by attribute.sort_order, attribute.id limit 1;

  insert into app.seller_category_configuration (seller_profile_id, store_id, mode)
  values (v_seller, v_store, 'trove') returning id into v_configuration;

  insert into app.seller_category_selection (configuration_id, category_id)
  values (v_configuration, v_category);

  if v_attribute is not null then
    insert into app.seller_attribute_selection (configuration_id, attribute_id)
    values (v_configuration, v_attribute);
  end if;

  insert into app.seller_custom_category (id, configuration_id, name, sort_order)
  values (v_custom_category, v_configuration, 'BE-NPM-02 rollback test', 1);

  insert into app.seller_custom_attribute_definition
    (id, configuration_id, custom_category_id, key, label, data_type, sort_order)
  values
    (v_custom_attribute, v_configuration, v_custom_category,
     'rollback_test_field', 'Rollback test field', 'text', 1);

  update app.seller_category_configuration
  set completed_at = now(), version = version + 1 where id = v_configuration;
  update app.seller_custom_category set name = 'BE-NPM-02 rollback verified'
  where id = v_custom_category and configuration_id = v_configuration;
  update app.seller_custom_attribute_definition set label = 'Rollback verified field'
  where id = v_custom_attribute and configuration_id = v_configuration;

  if not exists (
    select 1 from app.seller_category_configuration
    where id = v_configuration and version = 2 and completed_at is not null
  ) then raise exception 'configuration persistence assertion failed'; end if;
  if not exists (
    select 1 from app.seller_custom_category
    where id = v_custom_category and configuration_id = v_configuration and is_active
  ) then raise exception 'custom category persistence assertion failed'; end if;
  if not exists (
    select 1 from app.seller_custom_attribute_definition
    where id = v_custom_attribute and configuration_id = v_configuration and is_active
  ) then raise exception 'custom attribute persistence assertion failed'; end if;

  delete from app.seller_category_selection where configuration_id = v_configuration;
  delete from app.seller_attribute_selection where configuration_id = v_configuration;

  begin
    update app.seller_category_selection set created_at = created_at
    where configuration_id = v_configuration;
    raise exception 'selection UPDATE unexpectedly allowed';
  exception when insufficient_privilege then null;
  end;

  begin
    delete from app.seller_custom_category where id = v_custom_category;
    raise exception 'custom category DELETE unexpectedly allowed';
  exception when insufficient_privilege then null;
  end;

  begin
    delete from app.seller_category_configuration where id = v_configuration;
    raise exception 'configuration DELETE unexpectedly allowed';
  exception when insufficient_privilege then null;
  end;

    raise exception 'be_npm_02_test_rollback';
  exception when raise_exception then
    if sqlerrm <> 'be_npm_02_test_rollback' then raise; end if;
  end;

  if (select count(*) from app.seller_category_configuration) <> v_before_configuration
    or (select count(*) from app.seller_category_selection) <> v_before_category_selection
    or (select count(*) from app.seller_attribute_selection) <> v_before_attribute_selection
    or (select count(*) from app.seller_custom_category) <> v_before_custom_category
    or (select count(*) from app.seller_custom_attribute_definition) <> v_before_custom_attribute
  then
    raise exception 'rollback cleanup assertion failed';
  end if;
end
$test$;
