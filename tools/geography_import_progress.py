"""Generate a read-only query that identifies atomically completed import batches."""
from pathlib import Path
import json
values=[]
for p in sorted(Path('tmp/geography-import').glob('batch-*.sql')):
    raw=p.read_text(encoding='utf8').split("jsonb_array_elements('",1)[1].split("'::jsonb)",1)[0].replace("''", "'")
    first=json.loads(raw)[0]['id']
    values.append('('+str(int(p.stem.split('-')[1]))+",'"+first+"'::uuid)")
print("SELECT jsonb_agg(batch ORDER BY batch) AS complete FROM (VALUES "+','.join(values)+") b(batch,id) WHERE EXISTS(SELECT 1 FROM ref.geo_stage s JOIN ref.geo_import_run r ON r.id=s.run_id WHERE r.version='geonames-pk-013be82c07a6995d' AND s.id=b.id);")
