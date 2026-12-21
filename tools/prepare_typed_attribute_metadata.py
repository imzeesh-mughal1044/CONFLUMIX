"""Compile reviewed category controls into existing validation JSON; no operational values rewritten.

Existing category/definition IDs are checked against the reference export. New IDs are
deterministic UUIDv5, scoped by the existing category UUID and field key. The SQL refuses
drift or existing conflicting typed contracts. Missing choice catalogues are explicitly
extensible descriptive vocabularies, never invented dropdown facts or workflow statuses.
"""
from __future__ import annotations
import collections,json,re,uuid
from pathlib import Path
from compile_attribute_classification import normalized

UNITS={
 'kg — Yes':['kg'],'cm or inches — Yes':['cm','in'],'mm, cm or inches — Yes':['mm','cm','in'],
 'L — Yes':['L'],'Volts (V) — Yes':['V'],'GB, TB — Yes':['GB','TB'],'GB — Yes':['GB'],
 'Watts (W) — Yes':['W'],'Inches — Yes':['in'],'Watts (W) or Volts (V) — Yes':['W','V'],
 'L, kg or cubic feet — Yes':['L','kg','ft³'],'Minutes — Yes':['min'],'Inches (in) — Yes':['in'],
 'BTU/h or kW — Yes':['BTU/h','kW'],'ml or L — Yes':['ml','L'],'W, V or kW — Yes':['W','V','kW'],
 'kg, L or other relevant unit — Yes':['kg','L'],'Hz — Yes':['Hz'],'Hours — Yes':['h'],
 'g or kg — Yes':['g','kg'],'W, kW or V — Yes':['W','kW','V'],'Yes — Seconds, Minutes, Hours':['s','min','h'],
 'MP — Yes':['MP'],'cm or m — Yes':['cm','m'],'cc — Yes':['cc'],
 'km — Yes; store mileage unit consistently':['km'],'Yes — Pixels (px), Inches (in), Centimeters (cm)':['px','in','cm'],
 'Yes — Words':['word'],'Yes — Rows, Records, MB, GB':['row','record','MB','GB'],
 'mAh — Yes':['mAh'],'Wh or mAh — Yes; specify which measurement is used':['Wh','mAh'],'ms — Yes':['ms'],
 'Watts (W) or Volts (V), depending on specification — Yes':['W','V'],'Days or hours — Yes':['day','h'],
 'ml, L or g — Yes':['ml','L','g'],'cm, m or inches — Yes':['cm','m','in'],'ml, L or cups — Yes':['ml','L','cup (250 ml)'],
 'Pieces, g or kg — Yes where weight is used':['item','g','kg'],'mm for focal length — Yes when applicable':['mm'],
 'ml, L or kg — Yes':['ml','L','kg'],'Months, years or kg — Yes where numeric':['month','year','kg'],
 'g, kg or L — Yes':['g','kg','L'],'W, V or Wh where applicable — Yes':['W','V','Wh'],
 'V or W — Yes':['V','W'],'Depends on equipment; e.g. kg, L, units/hour — Yes':['kg','L','item/h'],
 'L, kg or other applicable unit — Yes':['L','kg'],'Yes — Percentage (%)':['%'],
 'Yes — Seconds, Minutes':['s','min'],'Yes — Frames Per Second (FPS)':['FPS'],
 'Yes — Words, Seconds, Minutes, Hours':['word','s','min','h'],'Yes — Pages':['page'],
 'Yes — Days, Weeks, Months':['day','week','month'],'Yes — Hours per Day, Hours per Week':['h/day','h/week'],
 'Yes — Minutes, Hours, Words':['min','h','word'],
}

def contract(row,old=None):
 control=row['input'];dtype=row['dataType'];name=row['name'];guidance=row['unitGuidance']
 units=UNITS.get(guidance)
 if '— Yes' in guidance or guidance.startswith('Yes —'):
  if not units:raise ValueError('Unreviewed measurement guidance: '+guidance)
 kind='boolean' if dtype=='boolean' else 'date' if dtype=='date' else 'integer' if dtype=='integer' else 'decimal' if dtype=='decimal' else 'multi_choice' if dtype=='string[]' else 'single_choice' if control.startswith('dropdown') else 'text'
 if units:kind='dimensions' if 'dimension' in name.lower() else 'measurement'
 elif dtype=='string' and 'url' in name.lower():kind='url'
 typed={'version':1,'type':kind,'source':'classification-20261221','unitGuidance':guidance}
 if units:typed.update(units=units,minimum=0)
 if kind=='dimensions':typed['components']=['width','height'] if row.get('mode')=='forge' else ['length','width','height']
 if kind in ('integer','decimal'):typed['minimum']=0
 if kind in ('single_choice','multi_choice'):
  if old and old.get('options'):typed['options']=old['options']
  else:typed.update(allowCustom=True,choicePolicy='Extensible descriptive values; report supplies no authoritative option catalogue.')
 return typed

def prepare(taxonomy,coverage,forge):
 cats={c['id']:c for c in taxonomy['categories']};defs={d['id']:d for d in taxonomy['attributes']};result=[]
 forge_by_name={normalized(c['label']):c for c in forge}
 for order,row in enumerate(coverage['mappedRows']):
  old=defs.get(row['definitionId']);category=cats[row['categoryId']]
  key=old['key'] if old else re.sub(r'[^a-z0-9]+','-',row['name'].lower()).strip('-')
  typed=contract(row,old);required=False
  if row['mode']=='forge':
   existing=forge_by_name.get(normalized(category['name']))
   if existing is None and category['name']=='Research':existing=forge_by_name[normalized('Research & Information Gathering')]
   if existing is None:raise ValueError('Missing existing FORGE UI category '+category['name'])
   fields=[f for f in existing['fields'] if normalized(f['label'])==normalized(row['name'])]
   if len(fields)!=1:raise ValueError('Ambiguous FORGE field '+row['name'])
   typed['legacyKeys']=[fields[0]['id']];required=fields[0]['required']
  result.append({'id':old['id'] if old else str(uuid.uuid5(uuid.UUID(category['id']),'attribute:'+key)),
   'category':category['id'],'mode':category['mode'],'slug':category['slug'],'key':key,'label':row['name'],
   'existing':old is not None,'required':required,'order':1000+order,'typed':typed})
 # HAVEN retains its approved nine fields, rather than copying product/task taxonomies.
 for old in taxonomy['attributes']:
  c=cats[old['categoryId']]
  if c['mode']!='haven' or not old['active']:continue
  typed={'version':1,'type':'date' if old['dataType']=='date' else 'text','source':'existing-haven-20261221'}
  result.append({'id':old['id'],'category':c['id'],'mode':c['mode'],'slug':c['slug'],'key':old['key'],'label':old['label'],'existing':True,'required':old['required'],'order':0,'typed':typed})
 if len({r['id'] for r in result})!=len(result):raise ValueError('Duplicate definition assignment')
 return result

def sql_for(rows):
 payload=json.dumps(rows,ensure_ascii=False,separators=(',',':'))
 return '''-- Approved additive typed-attribute scope, 21 December 2026.
-- Existing data_type/unit/required/options and operational JSON values are preserved.
-- New definitions use the existing text storage discriminator plus versioned validation.typed.
-- No table, grants, RLS, default privileges, business status or lifecycle activation changes.
SET LOCAL lock_timeout='10s';
SET LOCAL statement_timeout='90s';
CREATE TEMP TABLE typed_attribute_seed(payload jsonb) ON COMMIT DROP;
REVOKE ALL ON typed_attribute_seed FROM PUBLIC;
INSERT INTO typed_attribute_seed VALUES ($seed$'''+payload+'''$seed$::jsonb);
DO $check$
DECLARE r jsonb; d ref.category_attribute_definition; category_uuid uuid;
BEGIN
 FOR r IN SELECT value FROM typed_attribute_seed,jsonb_array_elements(payload) LOOP
  SELECT id INTO category_uuid FROM ref.category WHERE mode=r->>'mode' AND slug=r->>'slug' AND is_active;
  IF category_uuid IS DISTINCT FROM (r->>'category')::uuid THEN RAISE EXCEPTION 'Category drift for %',r->>'slug';END IF;
  IF (r->>'existing')::boolean THEN
   SELECT * INTO d FROM ref.category_attribute_definition WHERE id=(r->>'id')::uuid FOR UPDATE;
   IF NOT FOUND OR d.category_id<>category_uuid OR d.key<>r->>'key' OR NOT d.is_active THEN RAISE EXCEPTION 'Definition drift for %',r->>'label';END IF;
   IF d.validation ? 'typed' AND d.validation->'typed' IS DISTINCT FROM r->'typed' THEN RAISE EXCEPTION 'Conflicting typed metadata for %',d.id;END IF;
  ELSE
   IF EXISTS(SELECT 1 FROM ref.category_attribute_definition WHERE (category_id=category_uuid AND key=r->>'key' OR id=(r->>'id')::uuid) AND NOT(id=(r->>'id')::uuid AND category_id=category_uuid AND key=r->>'key' AND validation->'typed'=r->'typed')) THEN RAISE EXCEPTION 'New definition collision for %',r->>'label';END IF;
  END IF;
 END LOOP;
END $check$;
UPDATE ref.category_attribute_definition d SET validation=coalesce(d.validation,'{}'::jsonb)||jsonb_build_object('typed',r->'typed')
 FROM typed_attribute_seed s CROSS JOIN LATERAL jsonb_array_elements(s.payload) r
 WHERE (r->>'existing')::boolean AND d.id=(r->>'id')::uuid AND d.validation->'typed' IS DISTINCT FROM r->'typed';
INSERT INTO ref.category_attribute_definition(id,category_id,key,label,data_type,is_required,sort_order,validation)
 SELECT (r->>'id')::uuid,(r->>'category')::uuid,r->>'key',r->>'label','text',(r->>'required')::boolean,(r->>'order')::int,jsonb_build_object('typed',r->'typed')
 FROM typed_attribute_seed s CROSS JOIN LATERAL jsonb_array_elements(s.payload) r WHERE NOT(r->>'existing')::boolean
 ON CONFLICT(id) DO NOTHING;
DO $verify$
BEGIN
 IF EXISTS(SELECT 1 FROM typed_attribute_seed s CROSS JOIN LATERAL jsonb_array_elements(s.payload) r LEFT JOIN ref.category_attribute_definition d ON d.id=(r->>'id')::uuid WHERE d.id IS NULL OR d.validation->'typed' IS DISTINCT FROM r->'typed') THEN RAISE EXCEPTION 'Typed metadata postcondition failed';END IF;
END $verify$;
'''

def main():
 taxonomy=json.loads(Path('tmp/hosted-attribute-taxonomy.json').read_text(encoding='utf8'))
 coverage=json.loads(Path('docs/testing/ATTRIBUTE_CLASSIFICATION_COVERAGE_20261221.json').read_text(encoding='utf8'))
 forge=json.loads(Path('tmp/forge-authoring-fields.json').read_text(encoding='utf8'))
 rows=prepare(taxonomy,coverage,forge)
 Path('docs/testing/TYPED_ATTRIBUTE_METADATA_20261221.json').write_text(json.dumps(rows,ensure_ascii=False,indent=2),encoding='utf8')
 Path('docs/database/migrations/SHARED_TYPED_ATTRIBUTE_METADATA.sql').write_text(sql_for(rows),encoding='utf8')
 print(json.dumps({'definitions':len(rows),'existing':sum(r['existing'] for r in rows),'new':sum(not r['existing'] for r in rows),'types':dict(collections.Counter(r['typed']['type'] for r in rows))}))
if __name__=='__main__':main()
