"""Offline GeoNames candidate audit. Never imports or publishes geographic records."""
import argparse
from collections import Counter, defaultdict, deque
import csv
import hashlib
import io
import json
import math
from pathlib import Path
import unicodedata
import uuid
import zipfile


def audit(rows):
    rows = list(rows)
    counts = Counter(r['id'] for r in rows)
    sources = Counter(r['geonames_id'] for r in rows)
    nodes = {r['id']: r for r in rows}
    invalid = defaultdict(set)
    children = defaultdict(list)
    duplicates = defaultdict(list)
    for r in rows:
        key, parent = r['id'], r['parent_id']
        if counts[key] != 1 or sources[r['geonames_id']] != 1:
            invalid[key].add('duplicate_identity')
        if key != str(uuid.uuid5(uuid.NAMESPACE_URL, 'https://www.geonames.org/' + r['geonames_id'])):
            invalid[key].add('unstable_uuid')
        if not r['name'].strip() or r['normalized_name'] != unicodedata.normalize('NFKC', r['name']).casefold().strip():
            invalid[key].add('invalid_normalized_name')
        try:
            lat, lon = float(r['latitude']), float(r['longitude'])
            if not (math.isfinite(lat) and math.isfinite(lon) and -90 <= lat <= 90 and -180 <= lon <= 180):
                raise ValueError()
        except (ValueError, TypeError):
            invalid[key].add('invalid_coordinates')
        if parent:
            children[parent].append(key)
            if parent not in nodes:
                invalid[key].add('missing_parent')
            elif nodes[parent]['feature_code'] != 'PCLI' and r['region_code'] != nodes[parent]['region_code']:
                invalid[key].add('region_mismatch')
        elif r['feature_code'] != 'PCLI':
            invalid[key].add('unresolved_parent')
        if r['parent_status'] == 'unresolved':
            invalid[key].add('unresolved_parent')
        duplicates[(r['normalized_name'], parent)].append(key)
    # Iterative functional-graph traversal: O(V+E), without recursion depth limits.
    done = set()
    for start in nodes:
        path, positions, current = [], {}, start
        while current in nodes and current not in done and current not in positions:
            positions[current] = len(path)
            path.append(current)
            current = nodes[current]['parent_id']
        if current in positions:
            for key in path[positions[current]:]:
                invalid[key].add('cycle')
        done.update(path)
    queue = deque(invalid)
    while queue:
        for child in children[queue.popleft()]:
            if child not in invalid:
                invalid[child].add('invalid_ancestor')
                queue.append(child)
    return {
        'candidateRecords': len(rows), 'uniqueIds': len(nodes),
        'regions': dict(Counter(r['region_code'] for r in rows)),
        'regionRecords': sum(r['feature_code'] == 'ADM1' for r in rows),
        'quarantine': [{'id': key, 'reasons': sorted(reasons)} for key, reasons in sorted(invalid.items())],
        'reviewDuplicateGroups': [ids for ids in duplicates.values() if len(ids) > 1],
        'structurallyEligible': sum(1 for r in rows if r['id'] not in invalid),
        'coverage': 'Unverified source-derived administrative links; no verified marketplace memberships or official completeness claim.',
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archive', type=Path)
    parser.add_argument('--output', required=True, type=Path)
    args = parser.parse_args()
    with zipfile.ZipFile(args.archive) as archive:
        raw = archive.read('locations_candidates.csv')
        report = audit(csv.DictReader(io.StringIO(raw.decode('utf-8-sig'))))
        report['csvSha256'] = hashlib.sha256(raw).hexdigest()
        report['suppliedReport'] = json.loads(archive.read('validation_report.json'))
    report['archiveSha256'] = hashlib.file_digest(args.archive.open('rb'), 'sha256').hexdigest()
    report['license'] = 'GeoNames CC BY 4.0; supplied SOURCE_README.txt; attribution required.'
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, indent=2), encoding='utf8')
    print(json.dumps({k: report[k] for k in ('candidateRecords', 'uniqueIds', 'regionRecords', 'structurallyEligible')}))
    print('Quarantined:', len(report['quarantine']), 'duplicate-name review groups:', len(report['reviewDuplicateGroups']))


if __name__ == '__main__':
    main()
