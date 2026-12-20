"""Controlled analytical grain assertions; not authenticated acceptance."""
import unittest
import pandas as pd
from services.analytics.src.geography import geographic_labels
from services.analytics.src.haven_needs import need_summary
from services.analytics.src.haven_resources import ResourceAnalysisRequest, resource_analysis


class GeographicAnalysisTests(unittest.TestCase):
    def test_same_name_different_places_remain_separate(self):
        labels=geographic_labels(pd.DataFrame([
            {'locality':'Pakistan','locationId':'first-place','locationContext':'Punjab'},
            {'locality':'Pakistan','locationId':'second-place','locationContext':'Sindh'},
            {'locality':'Pakistan','locationId':'first-place','locationContext':'Punjab'},
        ]))
        self.assertEqual(labels.nunique(),2)
        self.assertEqual(labels.iloc[0],labels.iloc[2])

    def test_identical_parent_labels_still_use_ids(self):
        labels=geographic_labels(pd.DataFrame([{'locality':'Village','locationId':'aaaaaaaa-1'}, {'locality':'Village','locationId':'bbbbbbbb-2'}]))
        self.assertEqual(labels.nunique(),2)

    def test_legacy_label_does_not_merge_with_identified_place(self):
        labels=geographic_labels(pd.DataFrame([{'locality':'Lahore','locationId':'lahore-id'}, {'locality':'Lahore'}]))
        self.assertEqual(labels.nunique(),2)

    def test_same_id_is_one_group_despite_label_variation(self):
        labels=geographic_labels(pd.DataFrame([{'locality':'Lahore','locationId':'one'}, {'locality':'LAHORE','locationId':'one'}]))
        self.assertEqual(labels.nunique(),1)

    def test_need_summary_keeps_distinct_location_grain(self):
        rows=[dict(id=str(i),categoryName='Books',unit='items',required=5,fulfilled=0,status='published',urgency='standard',locality='Village',locationId=location,publishedAt='2026-12-20T10:00:00Z') for i,location in enumerate(['aaaaaaaa','bbbbbbbb'])]
        summary=need_summary(rows)
        self.assertEqual(len(summary['localities']),2)
        self.assertEqual(sum(row['value'] for row in summary['localities']),2)
        self.assertEqual(summary['quantities'][0]['requested'],10)

    def test_resource_counts_not_fabricated_by_geography(self):
        rows=[dict(id=str(i),category='Books',quantity=2,unit='items',condition='good',locality='Village',locationId=location) for i,location in enumerate(['aaaaaaaa','bbbbbbbb'])]
        result=resource_analysis(ResourceAnalysisRequest(resources=rows))
        self.assertEqual(result['total'],2)
        self.assertEqual(len(result['localities']),2)
        self.assertEqual(result['quantities'][0]['quantity'],4)

    def test_empty_stays_empty(self):
        self.assertEqual(resource_analysis(ResourceAnalysisRequest())['state'],'zero_observations')
        self.assertEqual(len(geographic_labels(pd.DataFrame())),0)


if __name__=='__main__':unittest.main()
