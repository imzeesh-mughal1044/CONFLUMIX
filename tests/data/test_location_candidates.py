import unittest
import uuid
from tools.validate_location_candidates import audit


def row(source, parent='', code='PCLI', region='04', name='Place'):
    return dict(id=str(uuid.uuid5(uuid.NAMESPACE_URL, 'https://www.geonames.org/'+source)),
                geonames_id=source, parent_id=parent, feature_code=code, region_code=region,
                name=name, normalized_name=name.casefold(), latitude='31', longitude='74', parent_status='root')


class CandidateAuditTests(unittest.TestCase):
    def test_valid_tree(self):
        root=row('1'); child=row('2',root['id'],'ADM1')
        self.assertEqual(audit([root,child])['structurallyEligible'],2)

    def test_missing_parent_quarantines_descendants(self):
        parent=row('1','unknown','PPL'); child=row('2',parent['id'],'PPL')
        self.assertEqual(len(audit([parent,child])['quarantine']),2)

    def test_cycle_quarantines_descendants(self):
        a,b=row('1'),row('2'); a['parent_id']=b['id']; b['parent_id']=a['id']
        c=row('3',a['id'],'PPL')
        self.assertEqual(len(audit([a,b,c])['quarantine']),3)

    def test_nonfinite_coordinates(self):
        a=row('1');a['latitude']='nan'
        self.assertEqual(audit([a])['structurallyEligible'],0)

    def test_names_are_reviewed_not_merged(self):
        self.assertEqual(len(audit([row('1'),row('2')])['reviewDuplicateGroups']),1)
        self.assertEqual(audit([row('1'),row('2')])['uniqueIds'],2)


if __name__ == '__main__':
    unittest.main()
