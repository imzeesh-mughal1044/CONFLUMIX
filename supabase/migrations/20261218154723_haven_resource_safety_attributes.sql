-- DON-03/04 safety fields reuse the existing typed shared taxonomy. No cross-mode mappings.
INSERT INTO ref.category_attribute_definition(category_id,key,label,data_type,is_required,sort_order)
SELECT c.id,v.key,v.label,v.type,v.required,v.position FROM (VALUES
 ('Food and Essential Supplies','haven_expiry','Food expiry date','date',true,1),
 ('Food and Essential Supplies','haven_storage','Storage requirements','text',true,2),
 ('Food and Essential Supplies','haven_packaging','Packaging condition','text',true,3),
 ('Electronics and Laptops','haven_functional','Functional condition and known faults','text',true,1),
 ('Medical or Mobility Equipment','haven_functional','Functional condition and known faults','text',true,1),
 ('Medical or Mobility Equipment','haven_safety','Relevant safety information','text',true,2),
 ('Clothing and Bedding','haven_size','Size or age group','text',false,1),
 ('Clothing and Bedding','haven_cleanliness','Cleanliness and wear','text',true,2),
 ('Education and Books','haven_level','Education level or subject','text',false,1)
) v(category,key,label,type,required,position) JOIN ref.category c ON c.name=v.category AND c.mode='haven' AND c.is_active
ON CONFLICT(category_id,key) DO NOTHING;
