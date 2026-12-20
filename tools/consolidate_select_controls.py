"""Preserve JSX props/options and native semantics while consolidating select wrappers."""
from pathlib import Path
import re,json
root=Path('apps/web/src/components')
changed=[]
for p in sorted(root.rglob('*.tsx')):
    if p.name=='theme-select.tsx':continue
    text=p.read_text(encoding='utf-8-sig')
    if not re.search(r'<select(?=[\s>])',text):continue
    backup=Path('tmp/select-control-baseline')/p
    if not backup.exists():backup.parent.mkdir(parents=True,exist_ok=True);backup.write_text(text,encoding='utf8')
    text=re.sub(r'<select(?=[\s>])','<ThemeSelect',text).replace('</select>','</ThemeSelect>')
    lines=text.splitlines(True)
    at=1 if lines and lines[0].strip() in ('"use client";',"'use client';") else 0
    lines.insert(at,'import {ThemeSelect} from "@/components/system/theme-select";\n')
    p.write_text(''.join(lines),encoding='utf8')
    changed.append(p.as_posix())
out=Path('docs/testing/SHARED_SELECT_INTEGRATION_20261220.json')
out.write_text(json.dumps({'files':changed,'boundary':'Native select props/options/handlers and authored marketplace classes retained; visual acceptance pending.'},indent=2),encoding='utf8')
print('Consolidated select controls in',len(changed),'components')
