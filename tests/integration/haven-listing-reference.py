"""Generate a credential-free Word reference from an authorized read-only inventory snapshot.

No database/network access. Output directory must already exist outside the repository.
Uses standard-library OOXML, avoiding a new dependency.
"""
import json,sys,zipfile,re
from pathlib import Path
from xml.sax.saxutils import escape

source=Path(sys.argv[1]).resolve();destination=Path(sys.argv[2]).resolve()
repo=Path(__file__).resolve().parents[2]
if not destination.parent.is_dir() or destination.is_relative_to(repo) or destination.name!='HAVEN_REAL_LISTING_MATCHING_TEST_REFERENCE.docx':
    raise SystemExit('Use the existing external CONFLUMIX-DEMO directory and exact requested filename.')
data=json.loads(source.read_text(encoding='utf-8'));parts=[]
def p(text='',style=None):
    text=str(text)
    if re.search(r'[\x00-\x08\x0b\x0c\x0e-\x1f]',text):raise ValueError('Invalid XML control in source; preserve/report rather than silently correcting it.')
    props=f'<w:pPr><w:pStyle w:val="{style}"/></w:pPr>' if style else ''
    runs='<w:r><w:t xml:space="preserve">'+escape(text).replace('\n','</w:t><w:br/><w:t xml:space="preserve">')+'</w:t></w:r>'
    parts.append('<w:p>'+props+runs+'</w:p>')
def value(v):return 'Unknown / NULL (not supplied)' if v is None else json.dumps(v,ensure_ascii=False,indent=2) if isinstance(v,(dict,list)) else str(v)
def field(label,v):p(label+': '+value(v))
categories={c['id']:c for c in data['categories']}
def ancestors(id):
    result=[];seen=set()
    while id and id not in seen:
        seen.add(id);c=categories.get(id)
        if not c:break
        result.append(c);id=c['parentId']
    return list(reversed(result))
p('CONFLUMIX — HAVEN Real Listing Matching Test Reference','Title')
field('Authorized read-only capture (UTC)',data['capturedAt'])
p('Demonstration and manual-testing reference. Exact current database values are retained, including spelling, punctuation, missing data, sample-labelled listings and inactive states. This is not proof of seller authenticity, a donation offer or completed fulfilment. No listing was modified to prepare this reference.')
p('Scope and privacy','Heading1')
p(f"{len(data['listings'])} existing listings, separated below by marketplace. Only listing content, taxonomy, prices, stock, status and publicly available location fields are included. No credentials, seller contacts, private addresses or payment records. Draft/inactive records are included as useful negative cases; their public URLs may correctly be unavailable. Source labels containing DEMO/sample are preserved and are not presented as independently verified commercial inventory.")
p('Implemented matching rules and exact score','Heading1')
for text in [
 'Stage 1: independent active marketplace/category-descendant, seller/account/store/participation, stock and condition filtering. Exclude sold, inactive, inaccessible and reserved stock. Linked item state/current marketplace is checked. Self-owned inventory is excluded.',
 'Stage 2: mandatory minimum/maximum/exact/accepted-values specifications. Structured definition UUIDs have priority. Explicitly labelled RAM/memory or storage/SSD/HDD can be extracted conservatively. Unknown, conflicting, absent, unsupported-unit or unresolved variant facts stay unconfirmed and do not generate eligible seller notices.',
 'Stage 3: normalized title/description/product-attribute tokens, stop words, controlled synonyms and PostgreSQL full-text rank. Brand/model-only titles can use an explicit product term in the description. A conflicting product/accessory title cannot qualify as the requested item.',
 'Stage 4: S=(0.40A+0.25T+0.15D+0.10Q+0.10L)/sum(applicable weights). A=passed selected checks/all selected checks, excluding no restriction; absent when none selected. T=unique need-title token coverage in listing title. D=0.8 × need title+description token coverage in listing description+structured values + 0.2 × fts/(0.1+fts), with fts=ts_rank_cd(simple listing title+description, plainto_tsquery(simple need title)). Q=min(1, free listing stock/current remaining need). L=1 for same reliable locality UUID, 0 for different UUIDs, absent when unknown. Round S to six decimal places; tie-break by marketplace, listing UUID then need UUID after eligible/unconfirmed class and descending score.',
 'Scores express relative relevance, not a donation probability or verified quality. Minimum failures cannot be overridden by text score. Attribute count outside organization-selected specifications earns no reward.',
 'Quantities can be partial. Underlying item pools are deduplicated; potential sale stock is not pledged, allocated or received. New/used estimates are alternative funding scenarios for the same quantity, never added; only an explicit maximum caps prices. Future sponsored checkout must use authoritative current seller quotes.',
 'Automatic reevaluation occurs each minute and through explicit refresh. Exact need/listing opportunities, content fingerprints, persistent notice keys and retained seller declines prevent unchanged repeated notifications. Stale opportunities deactivate. No automatic donation, purchase, financial deduction or inventory transfer.',
 'Numerical conversions are explicit and dimension-compatible: binary B/KB/MB/GB/TB, g/kg, ml/litre, mm/cm/m/inch, Hz/kHz/MHz/GHz, W/kW and mAh/Ah. Unsupported/absent units are not guessed.'
]:p(text)
p('Actual category and attribute structures','Heading1')
for mode,brand in [('trove','TROVE'),('reuse','RELAY')]:
    cats=[c for c in data['categories'] if c['mode']==mode];p(brand,'Heading2')
    p(f"{len(cats)} active categories; {sum(c['parentId'] is not None for c in cats)} have a configured parent. Parent and child IDs are marketplace-specific. RELAY has no configured children in this capture; the UI does not fabricate them." if mode=='reuse' else f"{len(cats)} active categories; {sum(c['parentId'] is not None for c in cats)} have a configured parent. Category UUIDs are distinct from RELAY.")
    for c in sorted(cats,key=lambda c:' / '.join(x['name'] for x in ancestors(c['id']))):
        p(' / '.join(x['name'] for x in ancestors(c['id']))+' ['+c['id']+']')
    used={x['category_id'] for x in data['listings'] if x['marketplace']==brand}
    p('Definitions on categories represented in current listings (including inherited parents):','Heading3')
    emitted=set()
    for id in used:
        for c in ancestors(id):
            if c['id'] in emitted:continue
            emitted.add(c['id']);p(c['name'],'Heading3')
            for a in c.get('attributes') or []:p(f"{a['label']} | UUID {a['id']} | key {a['key']} | type {a['type']} | unit {value(a['unit'])} | allowed values {value(a['options'])}")
    p('Seller-defined attributes are listed verbatim with each listing below. They retain their own UUIDs and values; similarly named fields are not silently merged. All organization specification controls are optional until explicitly made mandatory.')
for brand in ['TROVE','RELAY']:
    p(brand+' — actual existing listing inventory','Heading1')
    for x in data['listings']:
        if x['marketplace']!=brand:continue
        p(x['title'],'Heading2');field('Marketplace',brand);field('Listing identifier',x['id'])
        field('Exact title',x['title']);p('Exact stored description:','Heading3');p(value(x['description']))
        field('Category identifier',x['category_id']);field('Parent category',x['parent_category']);field('Selected category / subcategory',x['category']);field('Custom category identifier',x['custom_category_id']);field('Custom category',x['custom_category'])
        field('Product condition',x['condition']);field('Stored base listing price (PKR)',x['price']);field('Currency',x['currency']);field('Stored base quantity',x['quantity']);field('Listing status',x['status'])
        field('Listing availability',data.get('relayAvailability',{}).get(x['id']) if brand=='RELAY' else 'Derived from publication status and effective stock; no separate stored availability field')
        active=[v for v in (x['variants'] or []) if v['active']]
        field('Effective available stock basis',{'activeVariantStockSum':sum(v['quantity'] for v in active),'baseStockReplaced':True} if active else {'baseStock':x['quantity']})
        p('Effective stock is only matching-eligible when account/store/participation/category/status conditions also pass. Base and variant stocks are never added. Actual variant values are retained below; differing/unresolved mandatory variant facts cannot prove compatibility for the whole stock pool. Promotional checkout prices are not inferred from these stored base prices.')
        field('Public locality reference label',x['locality']);field('Public community city',x['community_city']);field('Public community area',x['community_area'])
        field('Direct frontend URL','http://localhost:3000/'+('new-products/' if brand=='TROVE' else 'reuse/')+x['id'])
        p('Structured attributes (exact stored definition snapshots/values)','Heading3');field('Attributes',x['structured_attributes'])
        p('Custom attributes (exact stored values)','Heading3');field('Custom attribute records',[a for a in (x['structured_attributes'] or []) if a.get('customId')])
        field('Raw listing attribute JSON',x['raw_attributes']);field('Variant records',x['variants'])
        expected={a['id']:a for c in ancestors(x['category_id']) for a in (c.get('attributes') or [])};present={a.get('id') for a in (x['structured_attributes'] or [])};missing=[a['label']+' ['+id+']' for id,a in expected.items() if id not in present]
        field('Standard category fields without an exact stored definition-ID value (not imputed)',missing)
p('Useful positive and negative manual cases','Heading1')
for x in data['listings']:
    if x['status'] not in ['active','published'] or not x['quantity']:
        p(f"Negative availability case: {x['marketplace']} {x['id']} — {x['title']}; stored status {x['status']}, base quantity {value(x['quantity'])}. Check variants and all eligibility rules; an inactive status must always exclude.")
    ram=[a for a in (x['structured_attributes'] or []) if a.get('key') and 'ram' in a['key'].lower()]
    if ram:p(f"Structured RAM comparison case: {x['marketplace']} {x['id']} — {x['title']}; exact RAM records: {value(ram)}. Select this exact marketplace/category definition and compare 8 GB minimum with the stored unit/value. Matching eligibility still requires current availability and all other mandatory checks.")
p('Coverage gaps and controlled tests','Heading1')
p('The real cohort concentrates on phones, tablets and laptops. It does not establish coverage for benches, refrigerators, clothing or books, multiple sellers contributing to one physically fulfilled need, rare units, ambiguous variants, cross-item duplicate stock, concurrent seller decisions or completed donation conversion. Controlled labelled fixtures and pure rules/database tests cover positive and negative RAM boundaries, partial 8+7 stock, contradictions, unconfirmed values, unit conversion, unrelated accessories, price scenarios, deduplication and stale opportunities. Fixtures are removed after testing; they are not included in this real-listing inventory. No actual donation or payment was created for this document.')
p('A suggested test case describes a property to verify, not a guarantee that the listing passes every current matching stage. Existing listing descriptions and missing values are never corrected or supplemented in this reference.')
body=''.join(parts)+'<w:sectPr><w:pgSz w:w="11906" w:h="16838"/><w:pgMar w:top="1134" w:right="1134" w:bottom="1134" w:left="1134"/></w:sectPr>'
document='<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:body>'+body+'</w:body></w:document>'
styles='''<?xml version="1.0" encoding="UTF-8"?><w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Calibri" w:hAnsi="Calibri"/><w:sz w:val="22"/></w:rPr></w:rPrDefault></w:docDefaults>'''
for name,size in [('Title',36),('Heading1',30),('Heading2',26),('Heading3',23)]:styles+=f'<w:style w:type="paragraph" w:styleId="{name}"><w:name w:val="{name}"/><w:pPr><w:keepNext/><w:spacing w:before="220" w:after="100"/></w:pPr><w:rPr><w:b/><w:color w:val="0B5D63"/><w:sz w:val="{size}"/></w:rPr></w:style>'
styles+='</w:styles>'
with zipfile.ZipFile(destination,'w',zipfile.ZIP_DEFLATED) as z:
    z.writestr('[Content_Types].xml','''<?xml version="1.0"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/><Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/></Types>''')
    z.writestr('_rels/.rels','''<?xml version="1.0"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/></Relationships>''')
    z.writestr('word/_rels/document.xml.rels','''<?xml version="1.0"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>''')
    z.writestr('word/document.xml',document.encode('utf-8'));z.writestr('word/styles.xml',styles)
print(f'Generated {destination} from {len(data["listings"])} exact listing records; no network or database writes.')
