"""Compile the approved report against an exported reference taxonomy, never business records.

This produces traceability and a metadata proposal, not an automatically applied migration.
Common/domain-controlled fields and schema recommendations are deliberately excluded from
category authoring. Missing choices are reported explicitly, never invented as existing data.
"""
from __future__ import annotations
import argparse,collections,hashlib,json,re
from pathlib import Path

def normalized(value:str)->str:
    return re.sub(r'[^a-z0-9]', '', value.casefold().replace('&','and'))

def descriptive_label(value:str)->str:
    """Match existing RELAY labels with explanatory suffixes, without renaming them."""
    value=re.sub(r',\s*(?:where|if)\s+.*$','',value,flags=re.I)
    value=re.sub(r'\s*\([^()]*\)\s*$','',value)
    return normalized(value)

ALIASES={('forge','Research & Information Gathering'):'Research',('trove','Televisions'):'TVs'}
NON_FIELDS={'Custom Attributes'}
EXPLICIT_CHILD_FIELDS={('trove','Arts, Crafts & Sewing','Fabric Length'):['Fabric'],('trove','Arts, Crafts & Sewing','Fabric Width'):['Fabric']}

def compile_report(text:str,taxonomy:dict)->dict:
    categories=taxonomy['categories'];definitions=taxonomy['attributes']
    mode='trove';enabled=False;parent=None;category=None;section='';rows=[];issues=[];headings=collections.defaultdict(list)
    def find(name:str,parent_id=None):
        target=ALIASES.get((mode,name),name)
        matches=[c for c in categories if c['mode']==mode and normalized(c['name'])==normalized(target) and (parent_id is None or c['parentId']==parent_id)]
        return matches[0] if len(matches)==1 else None
    for line_number,line in enumerate(text.splitlines(),1):
        if line.startswith('# CONFLUMIX'):
            mode='reuse' if 'RELAY' in line else 'forge' if 'FORGE' in line else 'trove'
            enabled=False;parent=None;category=None
        if line.startswith('# '):
            if mode=='trove':enabled='Category-Wise Attribute Classification' in line
            elif mode in ('reuse','forge'):enabled='Category-Specific Attributes' in line
        if not enabled:continue
        heading=re.fullmatch(r'(#{2,3}) (\d+)\. (.+)',line)
        if heading and ((mode=='trove' and heading[1]=='##') or (mode!='trove' and heading[1]=='###')):
            name=heading[3];category=find(name);parent=category;section='Parent Category Attributes';headings[mode].append(name)
            if category is None:issues.append({'line':line_number,'mode':mode,'name':name,'issue':'unresolved_classification'})
        elif line.startswith('### ') and mode=='trove':
            section=line[4:]
            if section=='Parent Category Attributes':category=parent
            elif section=='Subcategory-Specific Attributes':category=None
            else:
                category=find(section,parent['id'] if parent else None)
                if category is None:issues.append({'line':line_number,'mode':mode,'name':section,'issue':'unresolved_subcategory'})
        if not line.startswith('|'):continue
        cells=[s.strip() for s in line.strip('|').split('|')]
        if len(cells)!=4 or not cells[1].startswith(('text','dropdown','options','yes/no')):continue
        name,control,data_type,units=cells
        if name in NON_FIELDS:continue
        targets=[category] if category else []
        if mode=='trove' and section=='Subcategory-Specific Attributes' and parent:
            # The report does not assign these generic rows to specific children. Reuse
            # existing child assignments; do not spread e.g. watch movements to necklaces.
            targets=[c for c in categories if c['parentId']==parent['id'] and any(d['categoryId']==c['id'] and normalized(d['label'])==normalized(name) for d in definitions)]
            explicit=EXPLICIT_CHILD_FIELDS.get((mode,parent['name'],name))
            if explicit:targets=[c for c in categories if c['parentId']==parent['id'] and c['name'] in explicit]
        if not targets:
            issues.append({'line':line_number,'mode':mode,'name':name,'parent':parent['name'] if parent else None,'issue':'no_unambiguous_existing_attribute_assignment'})
        for target in targets:
            matches=[d for d in definitions if d['categoryId']==target['id'] and normalized(d['label'])==normalized(name)]
            # Retired duplicate definitions remain historical references, not new-input candidates.
            active_matches=[d for d in matches if d['active']]
            if len(active_matches)==1:matches=active_matches
            elif mode=='reuse':
                equivalent=[d for d in definitions if d['active'] and d['categoryId']==target['id'] and descriptive_label(d['label'])==descriptive_label(name)]
                if len(equivalent)==1:matches=equivalent
                elif not active_matches and matches:
                    issues.append({'line':line_number,'mode':mode,'name':name,'issue':'retired_definition_without_active_equivalent'})
            options=matches[0]['options'] if len(matches)==1 else None
            record={'mode':mode,'categoryId':target['id'],'category':target['name'],'line':line_number,'name':name,'input':control,'dataType':data_type,'unitGuidance':units,'definitionId':matches[0]['id'] if len(matches)==1 else None,'options':options}
            if len(matches)==1 and matches[0]['label']!=name:record['existingLabel']=matches[0]['label']
            if control.startswith(('dropdown','options')) and not options:
                record['choiceState']='requires_explicit_options_or_documented_open_choice'
            if len(matches)>1:issues.append({'line':line_number,'name':name,'issue':'ambiguous_existing_definition'})
            rows.append(record)
    counts={mode:len(headings[mode]) for mode in ('trove','reuse','forge')}
    if counts!={'trove':23,'reuse':35,'forge':40}:raise ValueError(f'Incomplete report parse: {counts}')
    keys=[(r['categoryId'],normalized(r['name'])) for r in rows]
    duplicates=[{'categoryId':k[0],'normalizedLabel':k[1],'rows':n} for k,n in collections.Counter(keys).items() if n>1]
    return {'normalizedTextSha256':hashlib.sha256(text.encode('utf8')).hexdigest(),'classificationCounts':counts,'mappedRows':rows,'issues':issues,'duplicateAssignments':duplicates,'boundaries':['No taxonomy rename or new marketplace category.','No operational values, statuses, ratings, ownership, assignments or protected IDs generated.','Report prose recommending a schema is not a migration instruction.','Missing choices are an integration issue, not fabricated persisted options.']}

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--report',type=Path,default=Path('For Agents/CONFLUMIX_Attribute_Classification.md'));parser.add_argument('--taxonomy',type=Path,required=True);parser.add_argument('--output',type=Path,required=True);args=parser.parse_args()
    result=compile_report(args.report.read_text(encoding='utf8'),json.loads(args.taxonomy.read_text(encoding='utf8')))
    result['reportSha256']=hashlib.sha256(args.report.read_bytes()).hexdigest()
    args.output.parent.mkdir(parents=True,exist_ok=True);args.output.write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
    print(json.dumps({'classifications':result['classificationCounts'],'mappedRows':len(result['mappedRows']),'existingDefinitions':sum(bool(r['definitionId']) for r in result['mappedRows']),'issues':dict(collections.Counter(i['issue'] for i in result['issues'])),'duplicateAssignments':len(result['duplicateAssignments'])}))
if __name__=='__main__':main()
