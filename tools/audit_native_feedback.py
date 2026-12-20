from pathlib import Path
import re
for p in sorted(Path('apps/web/src').rglob('*.tsx')):
    lines=p.read_text(encoding='utf-8-sig').splitlines()
    for n,line in enumerate(lines,1):
        if re.search(r'\b(?:window\.)?(?:confirm|alert|prompt)\(',line):
            print(p.as_posix()+':'+str(n)+':'+line[:1000])
