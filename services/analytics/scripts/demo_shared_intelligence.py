"""Reproducible academic demo, explicitly isolated fixtures. Never reads production.

Run from services/analytics:
  .venv/Scripts/python.exe scripts/demo_shared_intelligence.py
Outputs only to repository tmp/shared-intelligence-demo. No database/network access.
"""
from pathlib import Path
import sys
import json
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import seaborn as sns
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
fig, axes = plt.subplots(1, 2, figsize=(10, 4), constrained_layout=True)
sns.histplot(data=frame, x="fixture_price", bins=4, ax=axes[0], color="#0B5D63")
sns.boxplot(data=frame, x="fixture_category", y="fixture_price", ax=axes[1], color="#E2F0F0")
axes[0].set_title("Isolated fixture price distribution")
axes[1].set_title("Isolated fixture ranges; unusual values retained")
fig.suptitle("Academic demonstration — synthetic test fixtures only")
fig.savefig(output / "isolated-methodology.png", dpi=150)
plt.close(fig)
print("Saved labeled isolated demonstration to", output)
