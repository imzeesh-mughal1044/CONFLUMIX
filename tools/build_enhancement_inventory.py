"""Read-only source/report inventory; outputs traceability, never alters taxonomy."""
from pathlib import Path
import re,json,hashlib

root=Path(__file__).resolve().parents[1]
source=root/'For Agents/CONFLUMIX_Attribute_Classification.md'
text=source.read_text(encoding='utf8')
mode='trove'; category=''; section=''; rows=[]; headings={k:[] for k in ('trove','reuse','forge')}
for number,line in enumerate(text.splitlines(),1):
    if line.startswith('# CONFLUMIX'):
        mode='reuse' if 'RELAY' in line else 'forge' if 'FORGE' in line else 'trove'
    match=re.match(r'^(#{2,3}) (\d+)\. ([^|]+)$',line)
    if match and ((mode=='trove' and match[1]=='##' and int(match[2])<=23) or (mode!='trove' and match[1]=='###' and int(match[2])<=40)):
        category=match[3]; headings[mode].append(category)
    elif line.startswith('### '): section=line[4:]
    if line.startswith('|'):
        cells=[x.strip() for x in line.strip('|').split('|')]
        if len(cells)==4 and cells[1].startswith(('text','dropdown','options','yes/no')):
            rows.append(dict(mode=mode,category=category,section=section,line=number,name=cells[0],input=cells[1],dataType=cells[2],units=cells[3]))
patterns={
 'location':r'\b(locality|localityId|locality_id|locationId|location_id|latitude|longitude|city|province)\b',
 'attributes':r'\b(attributes|categoryFields|category_fields|allowedValues|allowed_values|definitionKey|definition_key)\b',
 'dropdowns':r'<select\b|role=["\x27](combobox|listbox)|<datalist\b',
 'feedback':r'\b(alert|confirm|prompt)\s*\(|role=["\x27](alert|status|dialog)|<dialog\b|\b(toast|setError|setNotice)\b',
}
inventory={k:[] for k in patterns}
for folder in ('apps/api','apps/web/src','services/analytics/src'):
    for p in sorted((root/folder).rglob('*')):
        if p.suffix not in ('.cs','.ts','.tsx','.py') or any(x in p.parts for x in ('bin','obj','node_modules','__pycache__')):continue
        lines=p.read_text(encoding='utf8',errors='replace').splitlines()
        for key,pattern in patterns.items():
            found=[n for n,line in enumerate(lines,1) if re.search(pattern,line,re.I)]
            if found:inventory[key].append(dict(path=p.relative_to(root).as_posix(),lines=found,status='inspection_required'))
out=root/'docs/testing/LOCATION_ATTRIBUTE_UI_COVERAGE_20261220.json'
out.write_text(json.dumps(dict(reportSha256=hashlib.sha256(source.read_bytes()).hexdigest(),classifications=headings,reportRows=rows,sourceInventory=inventory,scope='Static occurrence inventory, not acceptance or proof that every rendered variant is covered.'),indent=2),encoding='utf8')
print('Classification headings:',{k:len(v) for k,v in headings.items()},'typed report rows:',len(rows))
print('Source files by concern:',{k:len(v) for k,v in inventory.items()})
