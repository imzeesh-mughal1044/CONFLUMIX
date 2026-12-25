"""Academic numerical demonstration. ISOLATED SYNTHETIC FIXTURES ONLY.

No HTTP requests, DB access, account data, event submissions or historical claims.
Website charts remain React/Recharts; these figures are academic artifacts only.
"""
import json
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import seaborn as sns
from src.reuse_benchmark import BenchmarkRequest, BenchmarkObservation, analyze_reuse_benchmark
from src.intelligence_statistics import describe

prices = [100, 110, 120, 130, 140, 150, 160, 1000]
analysis = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=135, observations=[BenchmarkObservation(price=v) for v in prices]))
target = Path(__file__).resolve().parents[3]/"tmp"/"relay-resale-demo"
target.mkdir(parents=True, exist_ok=True)
(target/"isolated-statistics.json").write_text(json.dumps({"provenance": "ISOLATED SYNTHETIC FIXTURE; NOT MARKETPLACE ACTIVITY", "benchmark": analysis, "description": describe(prices)}, indent=2), encoding="utf-8")
fig, axes = plt.subplots(1, 2, figsize=(11, 4), layout="constrained")
sns.histplot(prices, bins=5, ax=axes[0], color="#0B5D63")
sns.boxplot(x=prices, ax=axes[1], color="#E2F0F0")
axes[0].set(title="Price frequency", xlabel="Fixture price (PKR)", ylabel="Observations")
axes[1].set(title="Quartiles and unusual value retained", xlabel="Fixture price (PKR)")
fig.suptitle("ISOLATED SYNTHETIC RELAY FIXTURE — not real analytical activity")
fig.savefig(target/"isolated-distribution.png", dpi=150)
plt.close(fig)
print("Isolated numerical demonstration written under tmp/relay-resale-demo; no external reads or writes.")
