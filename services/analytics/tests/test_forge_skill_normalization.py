import copy
import json

from fastapi.testclient import TestClient
from src.main import app
from src.discovery import discovery_summary
from src.forge_insights import insights


def task(index, label, declared=True):
    row = {"id": str(index), "status": "published", "publishedAt": "2026-12-16T00:00:00Z",
           "budget": 1000, "budgetType": "fixed", "currency": "PKR", "category": "Software",
           "skills": [label, label.swapcase()], "proposalCount": 0, "proposalDates": []}
    if declared:
        row["skillDeclarations"] = [{"key": "custom:data craft", "label": label}] * 2
    return row


def test_primary_heatmap_multivariate_and_discovery_share_identity_and_original_label():
    rows = [task(i, label) for i, label in enumerate(["Data Craft", "data craft", "DATA CRAFT", " data  craft "])]
    original = copy.deepcopy(rows)
    result = insights(rows + rows[:1], [])
    assert result["cohortSize"] == 4
    assert result["skills"] == [{"key": "custom:data craft", "label": "Data Craft", "value": 4,
                                 "percentage": 100, "profiles": 0, "demandToProfileRatio": None}]
    assert result["skillHeatmap"] == {"rows": ["Software"], "columns": ["Data Craft"], "values": [[4]]}
    for chart in result["multivariate"]:
        assert chart["matrix"]["rows"] == ["Software · Data Craft"]
        assert sum(sum(row) for row in chart["matrix"]["values"]) == 4
    assert discovery_summary(rows + rows[:1])["skills"] == [{"label": "Data Craft", "value": 4}]
    assert rows == original
    json.dumps(result, allow_nan=False)


def test_legacy_string_payloads_normalize_case_and_whitespace_without_relabeling():
    rows = [task(i, name, False) for i, name in enumerate(["Data Craft", "data craft", "DATA  CRAFT"])]
    assert discovery_summary(rows)["skills"] == [{"label": "Data Craft", "value": 3}]
    assert insights(rows)["skills"][0]["value"] == 3
    assert insights(rows)["skillHeatmap"]["columns"] == ["Data Craft"]


def test_reference_ids_remain_distinct_and_punctuation_is_not_erased():
    rows = [task(0, "SQL"), task(1, "SQL"), task(2, "C++"), task(3, "C#")]
    for row, key in zip(rows, ["ref:a", "ref:b", "custom:c++", "custom:c#"]):
        row["skillDeclarations"] = [{"key": key, "label": row["skills"][0]}]
    result = insights(rows)
    assert len(result["skills"]) == 4
    assert len(result["skillHeatmap"]["columns"]) == 4
    assert len(discovery_summary(rows)["skills"]) == 4
    assert all(row["value"] == 1 for row in result["skills"])


def test_http_routes_accept_declarations_and_keep_existing_response_shape():
    rows = [task(i, name) for i, name in enumerate(["Data Craft", "data craft", "DATA CRAFT"])]
    client = TestClient(app)
    discovery = client.post("/forge/discovery-summary", json={"tasks": rows})
    analytical = client.post("/forge/insights", json={"tasks": rows, "availability": []})
    assert discovery.status_code == analytical.status_code == 200
    assert discovery.json()["skills"] == [{"label": "Data Craft", "value": 3}]
    assert analytical.json()["skillHeatmap"]["values"] == [[3]]
    assert analytical.json()["skills"][0]["value"] == 3


def test_empty_invalid_and_other_categories_keep_correct_per_task_denominators():
    rows = [task(0, "Data Craft"), task(1, "DATA CRAFT")]
    rows[1]["category"] = "Data"
    rows.append({**task(2, "ignored"), "skillDeclarations": [], "skills": []})
    result = insights(rows)
    assert result["skills"][0]["value"] == 2
    assert result["skills"][0]["percentage"] == 2 / 3 * 100
    assert sum(row[0] for row in result["skillHeatmap"]["values"]) == 2
    assert discovery_summary([])["skills"] == []
