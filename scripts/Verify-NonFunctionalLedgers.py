"""Read-only structural/full-requirement reconciliation; never infers compliance."""
import argparse
import csv
import json
import re
from collections import Counter, defaultdict
from pathlib import Path
from xml.etree import ElementTree as ET
from zipfile import ZipFile

parser = argparse.ArgumentParser()
parser.add_argument("--assignment", type=Path, required=True)
parser.add_argument("--security-document", type=Path, required=True)
parser.add_argument("--output", type=Path)
args = parser.parse_args()
allowed = {"COMPLETE AND VERIFIED", "IMPLEMENTED BUT UNVERIFIED", "PARTIALLY IMPLEMENTED", "NOT IMPLEMENTED",
           "BLOCKED — APPROVAL REQUIRED", "BLOCKED — EXTERNAL DEPENDENCY", "NOT APPLICABLE — JUSTIFIED"}
original = args.assignment.read_text(encoding="utf-8-sig")
sections = list(re.finditer(r"^## (\d+)\. (.+)$", original, re.M))
assert [int(match[1]) for match in sections] == list(range(1, 97))
ledger = Path("docs/testing/NON_FUNCTIONAL_96_POINT_ACCEPTANCE_LEDGER.md").read_text(encoding="utf-8-sig")
points = list(re.finditer(r"^## Point (\d+)\. (.+)$", ledger, re.M))
assert [int(match[1]) for match in points] == list(range(1, 97))
assignment_counts = Counter()
for index, (source, point) in enumerate(zip(sections, points)):
    assert source[2] == point[2], f"Point title changed: {index+1}"
    expected = original[source.end():sections[index+1].start() if index+1 < 96 else len(original)].strip()
    expected = re.sub(r"\n---\s*(?:\n# PART[^\n]*)?\s*$", "", expected).strip()
    block = ledger[point.end():points[index+1].start() if index+1 < 96 else len(ledger)]
    actual = block.split("### Original requirement (verbatim)", 1)[1].split("### Individual subrequirements", 1)[0].strip()
    assert expected == actual, f"Original requirement changed: {index+1}"
    status = re.search(r"\*\*Final acceptance status:\*\* (.+)\.", block)[1]
    assert status in allowed
    assert f"| [{index+1}](#point-{index+1}) | {point[2]} | {status} |" in ledger
    assignment_counts[status] += 1
for status in allowed:
    assert f"| {status} | {assignment_counts[status]} |" in ledger, f"Stale summary: {status}"

with ZipFile(args.security_document) as archive:
    root = ET.fromstring(archive.read("word/document.xml"))
ns = {"w": "http://schemas.openxmlformats.org/wordprocessingml/2006/main"}
controls = []
for paragraph in root.findall(".//w:p", ns):
    text = "".join(item.text or "" for item in paragraph.findall(".//w:t", ns)).strip()
    if not text:
        continue
    if re.match(r"^\d+\.\s+[A-Z]", text):
        continue
    if match := re.match(r"^(\d+\.\d+)\s+(.+)$", text):
        controls.append({"id": match[1], "title": match[2], "requirements": []})
    elif controls:
        controls[-1]["requirements"].append(text)
rows = list(csv.DictReader(Path("docs/security/SECURITY_CONTROL_COMPLIANCE_MATRIX.csv").open(encoding="utf-8-sig", newline="")))
assert len(rows) == len(controls) == 247
assert len({row["control_id"] for row in rows}) == len(rows)
assert {row["control_id"] for row in rows} == {control["id"] for control in controls}
by_id = {row["control_id"]: row for row in rows}
section_counts = defaultdict(Counter)
for control in controls:
    row = by_id[control["id"]]
    assert row["requirement_summary"] == control["title"]
    assert row["full_requirement"] == " | ".join(control["requirements"]), f"Control body changed: {control['id']}"
    assert row["final_status"] in allowed
    for field in row:
        assert row[field].strip(), f"Missing evidence/qualification field: {control['id']} {field}"
    section_counts[row["document_section"]][row["final_status"]] += 1
assert len(section_counts) == 18
report = {"assignment_points": 96, "assignment_status_counts": dict(assignment_counts), "security_controls": 247,
          "security_status_counts": dict(Counter(row["final_status"] for row in rows)),
          "security_section_counts": {section: dict(values) for section, values in section_counts.items()},
          "verification": "All original96 requirement bodies and all247 Word control bodies match exactly. Counts/evidence fields structurally reconciled; this does not prove implementation claims."}
if args.output:
    args.output.write_text(json.dumps(report, indent=2), encoding="utf-8")
print(json.dumps({"assignment_points": 96, "security_controls": 247, "sections": 18, "full_requirement_bodies_match": True}))
