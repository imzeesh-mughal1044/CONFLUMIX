"""Prepare owner-executed MCP staging batches; never connects to a database."""
import argparse,csv,io,json,unicodedata,zipfile,hashlib
from pathlib import Path
from validate_location_candidates import audit

def prepare(archive_path,output):
    with zipfile.ZipFile(archive_path) as z:
        raw=z.read('locations_candidates.csv')
        rows=list(csv.DictReader(io.StringIO(raw.decode('utf8'))))
        result=audit(rows)
        supplied=json.loads(z.read('validation_report.json'))
    checksum=hashlib.sha256(raw).hexdigest()
    rejected={r['id'] for r in result['quarantine']}
    types={'PCLI':'country','ADM1':'region','ADM2':'district','ADM3':'subdivision','ADM4':'subdivision','PPLX':'area'}
    valid=[]
    for r in rows:
        if r['id'] in rejected:continue
        r['type']=types.get(r['feature_code'],'settlement')
        names=([r['name']]+r['alternate_names'].split(','))
        aliases={unicodedata.normalize('NFKC',n).casefold().strip():n.strip() for n in names if n.strip()}
        r['aliases']=[{'name':v,'normalized':k} for k,v in aliases.items()]
        del r['alternate_names']
        valid.append(r)
    output.mkdir(parents=True,exist_ok=True)
    manifest={'version':'geonames-pk-'+checksum[:16],'checksum':checksum,'eligible':len(valid),'quarantined':result['quarantine'],'duplicateReviewGroups':len(result['reviewDuplicateGroups']),'sourceReport':supplied,'license':'GeoNames CC BY 4.0','source':'User-supplied candidate archive; inferred admin links, not verified marketplace memberships'}
    (output/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf8')
    (output/'review.json').write_text(json.dumps(result,indent=2),encoding='utf8')
    for start in range(0,len(valid),750):
        batch=valid[start:start+750]
        data=json.dumps(batch,ensure_ascii=False,separators=(',',':')).replace("'","''")
        sql="INSERT INTO ref.geo_stage(run_id,id,payload) SELECT r.id,(v->>'id')::uuid,v FROM ref.geo_import_run r CROSS JOIN jsonb_array_elements('"+data+"'::jsonb) v WHERE r.version='"+manifest['version']+"' AND r.state='staging' ON CONFLICT(run_id,id) DO UPDATE SET payload=excluded.payload WHERE ref.geo_stage.payload=excluded.payload;"
        (output/f'batch-{start//750:04}.sql').write_text(sql,encoding='utf8')
    print(json.dumps({'manifest':manifest,'batches':(len(valid)+749)//750},ensure_ascii=False))

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive',type=Path);parser.add_argument('--output',type=Path,required=True)
    args=parser.parse_args();prepare(args.archive,args.output)
