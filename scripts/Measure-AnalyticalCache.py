"""Serial actual-function cache experiment with synthetic fixtures, no DB/API."""
import asyncio
import json
import runpy
import statistics
import sys
import time
import tracemalloc
from datetime import datetime, timezone
from pathlib import Path

root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root / "services/analytics"))
fixture = runpy.run_path(str(root / "services/analytics/tests/test_computation_equivalence.py"))


def stats(values):
    ordered = sorted(values)
    return {"n": len(values), "median_ms": statistics.median(values), "p95_ms": ordered[-1], "maximum_ms": ordered[-1]}


async def main():
    results = []
    for name, calculate, payload in fixture["CASES"]:
        cache, read = await fixture["scenario"](name, calculate, payload)
        cold, warm, cpu = [], [], []
        for _ in range(5):
            cache.clear()
            start, processor = time.perf_counter(), time.process_time()
            fresh = await read()
            cold.append(1000 * (time.perf_counter() - start))
            cpu.append(1000 * (time.process_time() - processor))
            start = time.perf_counter()
            cached = await read()
            warm.append(1000 * (time.perf_counter() - start))
            assert fresh == cached
        cache.clear()
        tracemalloc.start()
        await read()
        _, peak = tracemalloc.get_traced_memory()
        tracemalloc.stop()
        results.append({"mode": name, "cold": stats(cold), "warm": stats(warm),
                        "cold_process_cpu": stats(cpu), "traced_python_peak_bytes_separate_run": peak,
                        "cache_response_bytes": cache.bytes, "entries": len(cache.entries), "exact_equivalence": True})
        print(f"Measured actual {name} computation and equivalent cached result", flush=True)
    Path(sys.argv[1]).write_text(json.dumps({"utc": datetime.now(timezone.utc).isoformat(),
        "conditions": "Five serial synthetic24-row cold/warm pairs per actual analytical function. No browser, hosted records or network. p95 at n5 is maximum; not load capacity. Separate tracemalloc run excludes native/RSS completeness and does not affect timing samples.",
        "results": results}, indent=2), encoding="utf-8")


if __name__ == "__main__":
    asyncio.run(main())
