"""Record verified BE-NPM-05 live acceptance artifacts in the isolated demo manifest."""
from __future__ import annotations

import json
import os
from datetime import datetime, timezone
from pathlib import Path

manifest_path = Path(__file__).resolve().parents[2].with_name("CONFLUMIX-DEMO") / "manifest.json"
manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
now = datetime.now(timezone.utc).isoformat()

drafts = [
    ("f78d3811-0396-47e4-b2ff-17532b822475", "[BE-NPM-05 DEMO] Infinix Smart 8 4GB/64GB", None, None, "8d310717-c518-570a-9ede-28abbcc24708"),
    ("829fe9de-4235-424a-8b7a-bafe871786e2", "[BE-NPM-05 DEMO] Infinix Smart 8 4GB/64GB", 12999, 10, "13a13a6b-deb7-5959-a4c2-bb74e3e93f8d"),
    ("8f887324-193a-477d-aedb-b65beceb2069", "[BE-NPM-05 DEMO] Nokia 105 Classic", 12999, 10, "13a13a6b-deb7-5959-a4c2-bb74e3e93f8d"),
]
existing = {item.get("productId") for item in manifest["products"]}
for product_id, title, price, quantity, operation_id in drafts:
    if product_id not in existing:
        manifest["products"].append({"productId": product_id, "title": title,
            "intendedStatus": "draft", "actualStatus": "draft", "actualPrice": price,
            "actualQuantity": quantity, "importOperationId": operation_id,
            "lastAction": "BE-NPM-05 authenticated CSV draft import", "verifiedAt": now})

for operation_id, source in [
    ("8d310717-c518-570a-9ede-28abbcc24708", "06_minimal_draft_products.csv"),
    ("13a13a6b-deb7-5959-a4c2-bb74e3e93f8d", "03_missing_values_products.csv"),
]:
    if not any(item.get("operationId") == operation_id for item in manifest["imports"]):
        manifest["imports"].append({"operationId": operation_id, "sourceFile": source,
            "status": "completed", "createdProductIds": [row[0] for row in drafts if row[4] == operation_id],
            "verifiedAt": now})

bulk_id = "300af696-d475-512d-8faa-32f507ccc11a"
rollback_id = "12a37e97-1340-5f2c-beb2-68b60f933221"
if not any(item.get("operationId") == bulk_id for item in manifest["bulkOperations"]):
    manifest["bulkOperations"].append({"operationId": bulk_id, "type": "relative_price_increase_1_percent",
        "status": "completed_and_rolled_back", "changedProductCount": 2,
        "rollbackOperationId": rollback_id, "originalPricesRestored": True, "verifiedAt": now})
manifest["updatedAt"] = now

temporary = manifest_path.with_suffix(".json.tmp")
with temporary.open("w", encoding="utf-8", newline="\n") as handle:
    json.dump(manifest, handle, ensure_ascii=False, indent=2)
    handle.write("\n")
os.replace(temporary, manifest_path)
print("PASS isolated demonstration manifest updated; three draft IDs and four operation IDs recorded")
