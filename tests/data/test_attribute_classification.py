"""Report compiler invariants; no hosted access or mutation."""
import importlib.util,unittest
from pathlib import Path
spec=importlib.util.spec_from_file_location('classification',Path(__file__).resolve().parents[2]/'tools/compile_attribute_classification.py')
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)

class ClassificationTests(unittest.TestCase):
    def test_names_normalize_without_guessing_hierarchy(self):
        self.assertEqual(module.normalized('Arts, Crafts & Sewing'),'artscraftsandsewing')
        self.assertNotEqual(module.normalized('Desktop Computers'),module.normalized('Laptops'))
    def test_source_aliases_preserve_taxonomy(self):
        self.assertEqual(module.ALIASES[('trove','Televisions')],'TVs')
        self.assertEqual(module.ALIASES[('forge','Research & Information Gathering')],'Research')
    def test_fabric_fields_have_explicit_narrow_scope(self):
        self.assertEqual(module.EXPLICIT_CHILD_FIELDS[('trove','Arts, Crafts & Sewing','Fabric Length')],['Fabric'])
    def test_incomplete_report_rejected(self):
        with self.assertRaises(ValueError):module.compile_report('# CONFLUMIX — NEW PRODUCT MARKETPLACE (TROVE)\n',{'categories':[],'attributes':[]})
if __name__=='__main__':unittest.main()
