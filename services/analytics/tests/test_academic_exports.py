"""Supported academic entry points must run in the same Pillow-free environment."""
from pathlib import Path
import subprocess
import sys

import pytest

ROOT = Path(__file__).resolve().parents[3]


@pytest.mark.parametrize("script,artifact", [
    ("services/analytics/scripts/demo_shared_intelligence.py", "tmp/shared-intelligence-demo/isolated-methodology.png"),
    ("services/analytics/scripts/demo_relay_resale.py", "tmp/relay-resale-demo/isolated-distribution.png"),
    ("services/analytics/scripts/demo_forge_intelligence.py", "tmp/forge-intelligence-eda/isolated-skill-cooccurrence.png"),
    ("services/analytics/demo/trove_commercial_demo.py", ".tmp/trove-intelligence/isolated-academic-demo.png"),
    ("scripts/demo_haven_intelligence.py", "tmp/haven-intelligence-eda/ISOLATED_age_distribution.png"),
])
def test_academic_script_preserves_export(script, artifact):
    result = subprocess.run([sys.executable, "-X", "utf8", str(ROOT / script)], cwd=ROOT,
                            capture_output=True, text=True, encoding="utf-8", timeout=90, check=False)
    assert result.returncode == 0, result.stderr
    assert (ROOT / artifact).read_bytes().startswith(b"\x89PNG\r\n\x1a\n")
