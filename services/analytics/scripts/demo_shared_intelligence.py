"""Reproducible academic demo, explicitly isolated fixtures. Never reads production.

Run from services/analytics:
  .venv/Scripts/python.exe scripts/demo_shared_intelligence.py
Outputs only to repository tmp/shared-intelligence-demo. No database/network access.
"""
from pathlib import Path
import sys
import json
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from src.charts import histogram as render_histogram
from src.academic_charts import boxes, save_panels
import pandas as pd
from src.intelligence_statistics import describe, histogram, correlation, crosstab

output = Path(__file__).resolve().parents[3] / "tmp" / "shared-intelligence-demo"
output.mkdir(parents=True, exist_ok=True)
frame = pd.DataFrame({"fixture_price": [100, 120, 120, 150, 160, 180, 200, 800],
                      "fixture_views": [3, 6, 4, 8, 9, 7, 10, 12],
                      "fixture_category": ["A", "A", "A", "B", "B", "B", "B", "A"]})
result = {"fixtureOnly": True, "source": "Explicit isolated observations in demo_shared_intelligence.py; not CONFLUMIX activity",
          "prices": describe(frame.fixture_price.tolist()), "histogram": histogram(frame.fixture_price.tolist(), bins=4),
          "correlation": correlation(list(zip(frame.fixture_price, frame.fixture_views))),
          "crossTabulation": crosstab(frame.to_dict("records"), "fixture_category", "fixture_views")}
(output / "methodology.json").write_text(json.dumps(result, indent=2, allow_nan=False), encoding="utf-8")
save_panels(output / "isolated-methodology.png", "Academic demonstration — synthetic test fixtures only", [
    render_histogram(frame.fixture_price, 4, "Isolated fixture price distribution", "Fixture price", "Observations"),
    boxes({name: group.fixture_price for name, group in frame.groupby("fixture_category", sort=False)},
          "Isolated fixture ranges; unusual values retained", "Fixture category", "Fixture price")])
print("Saved labeled isolated demonstration to", output)
