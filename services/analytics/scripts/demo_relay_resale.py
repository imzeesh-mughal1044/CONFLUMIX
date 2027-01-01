"""Academic numerical demonstration. ISOLATED SYNTHETIC FIXTURES ONLY.

No HTTP requests, DB access, account data, event submissions or historical claims.
Website charts remain React/Recharts; these figures are academic artifacts only.
"""
import json
from pathlib import Path
import sys
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from src.charts import histogram
from src.academic_charts import boxes, save_panels
from src.reuse_benchmark import BenchmarkRequest, BenchmarkObservation, analyze_reuse_benchmark
from src.intelligence_statistics import describe

prices = [100, 110, 120, 130, 140, 150, 160, 1000]
analysis = analyze_reuse_benchmark(BenchmarkRequest(askingPrice=135, observations=[BenchmarkObservation(price=v) for v in prices]))
target = Path(__file__).resolve().parents[3]/"tmp"/"relay-resale-demo"
target.mkdir(parents=True, exist_ok=True)
(target/"isolated-statistics.json").write_text(json.dumps({"provenance": "ISOLATED SYNTHETIC FIXTURE; NOT MARKETPLACE ACTIVITY", "benchmark": analysis, "description": describe(prices)}, indent=2), encoding="utf-8")
save_panels(target / "isolated-distribution.png", "ISOLATED SYNTHETIC RELAY FIXTURE — not real analytical activity", [
    histogram(prices, 5, "Price frequency", "Fixture price (PKR)", "Observations"),
    boxes({"Fixture price": prices}, "Quartiles and unusual value retained", "Fixture price (PKR)", "", horizontal=True)])
print("Isolated numerical demonstration written under tmp/relay-resale-demo; no external reads or writes.")
