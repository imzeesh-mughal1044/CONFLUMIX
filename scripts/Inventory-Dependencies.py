"""Version/license-metadata inventory; no registry credentials or absolute paths."""
import csv
import json
import subprocess
import sys
from pathlib import Path

rows = []
for scope, lock_path in [("root", Path("package-lock.json")), ("web", Path("apps/web/package-lock.json"))]:
    lock = json.loads(lock_path.read_text(encoding="utf-8-sig"))
    for key, value in lock.get("packages", {}).items():
        if not key or "node_modules/" not in key:
            continue
        rows.append({"ecosystem": "npm", "scope": scope, "name": key.rsplit("node_modules/", 1)[-1],
                     "version": value.get("version", "unrecorded"), "declared_license": value.get("license", "not recorded"),
                     "classification": "development" if value.get("dev") else "runtime-or-transitive"})
assets = Path("apps/api/obj/project.assets.json")
if assets.exists():
    for name, details in json.loads(assets.read_text(encoding="utf-8-sig")).get("libraries", {}).items():
        if details.get("type") == "package":
            package, version = name.rsplit("/", 1)
            rows.append({"ecosystem": "nuget", "scope": "api", "name": package, "version": version,
                         "declared_license": "not recorded in assets", "classification": "runtime-or-transitive"})
code = """import importlib.metadata as m,json
print(json.dumps([{'ecosystem':'pypi','scope':'analytics-installed','name':d.metadata['Name'],'version':d.version,'declared_license':(d.metadata.get('License-Expression') or d.metadata.get('License') or 'not recorded').splitlines()[0][:100],'classification':'installed runtime/test; see requirements manifests'} for d in m.distributions()]))
"""
python = Path("services/analytics/.venv/Scripts/python.exe")
if not python.exists():
    python = Path("services/analytics/.venv/bin/python")
rows.extend(json.loads(subprocess.check_output([str(python.resolve()), "-c", code], text=True)))
output = Path(sys.argv[1])
with output.open("w", newline="", encoding="utf-8-sig") as stream:
    writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
    writer.writeheader(); writer.writerows(rows)
print(f"Recorded {len(rows)} dependency entries. Metadata inventory only; license compatibility and a standardized SBOM are separate reviews.")
