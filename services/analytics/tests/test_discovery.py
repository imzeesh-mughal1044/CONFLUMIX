from src.discovery import discovery_summary
import pytest
from fastapi.testclient import TestClient
from src.main import app


BASE_TASK = {"id": "task-a", "budget": 100, "budgetType": "fixed", "currency": "PKR", "category": "Design"}


def test_empty_does_not_invent_budgets():
    result = discovery_summary([])
    assert result == {"sampleSize": 0, "budgets": [], "skills": [], "categories": []}


def test_missing_budgets_and_duplicates_and_hourly_separation():
    fixed = {"id": "a", "budget": 100, "budgetType": "fixed", "currency": "PKR", "category": "Design", "skills": ["Design", "Design"]}
    result = discovery_summary([fixed, fixed, {"id": "b", "budget": None, "budgetType": "fixed", "currency": "PKR", "category": "Design", "skills": ["Design"]}, {"id": "c", "budget": 10, "budgetType": "hourly", "currency": "PKR", "category": "Writing", "skills": ["Writing"]}])
    assert result["sampleSize"] == 3
    assert len(result["budgets"]) == 2
    assert result["budgets"][0]["mean"] == 100
    assert result["skills"][0] == {"label": "Design", "value": 2}
    assert result["categories"][0] == {"label": "Design", "value": 2}


@pytest.mark.parametrize("skills", [None, []])
def test_optional_skills_http_and_direct_call(skills):
    row = {**BASE_TASK, "skills": skills}
    with TestClient(app) as client:
        response = client.post("/forge/discovery-summary", json={"tasks": [row]})
    assert response.status_code == 200
    result = response.json()
    assert result["sampleSize"] == 1
    assert result["skills"] == []
    assert result["budgets"][0]["mean"] == 100
    assert discovery_summary([row])["skills"] == []


def test_missing_optional_skills_does_not_iterate_pandas_nan():
    with TestClient(app) as client:
        response = client.post("/forge/discovery-summary", json={"tasks": [BASE_TASK]})
    assert response.status_code == 200
    assert response.json()["skills"] == []
    assert response.json()["budgets"][0]["mean"] == 100
    assert discovery_summary([BASE_TASK])["skills"] == []


@pytest.mark.parametrize("row", [{}, {"id": None}, {"id": ""}, {"id": 123}])
def test_malformed_task_identity_returns_422(row):
    with TestClient(app) as client:
        response = client.post("/forge/discovery-summary", json={"tasks": [row]})
    assert response.status_code == 422


@pytest.mark.parametrize("skills", ["Design", 7, 1.5, True, {}, [42], [None], [{}], [["Design"]], ["Design", None]])
def test_incorrectly_typed_skills_returns_422(skills):
    with TestClient(app) as client:
        response = client.post("/forge/discovery-summary", json={"tasks": [{**BASE_TASK, "skills": skills}]})
    assert response.status_code == 422
    assert any("skills" in error["loc"] for error in response.json()["detail"])


@pytest.mark.parametrize("field,value", [
    ("budget", {}), ("budget", []), ("budget", "Infinity"),
    ("budgetType", {}), ("currency", []), ("category", {}),
])
def test_malformed_discovery_scalars_return_422(field, value):
    with TestClient(app) as client:
        response = client.post("/forge/discovery-summary", json={"tasks": [{**BASE_TASK, field: value}]})
    assert response.status_code == 422


@pytest.mark.parametrize("tasks", [None, {}, "invalid", [None], [[]]])
def test_malformed_record_containers_return_422(tasks):
    with TestClient(app) as client:
        response = client.post("/forge/discovery-summary", json={"tasks": tasks})
    assert response.status_code == 422


def test_empty_body_and_optional_null_fields_preserve_empty_observations():
    with TestClient(app) as client:
        empty = client.post("/forge/discovery-summary", json={})
        optional = client.post("/forge/discovery-summary", json={"tasks": [{
            "id": "task-a", "budget": None, "budgetType": None, "currency": None,
            "category": None, "skills": None,
        }]})
    assert empty.status_code == optional.status_code == 200
    assert empty.json() == {"sampleSize": 0, "budgets": [], "skills": [], "categories": []}
    assert optional.json() == {"sampleSize": 1, "budgets": [], "skills": [], "categories": []}


@pytest.mark.parametrize("skills", ["Design", 7, float("nan"), {}, [None, {}, ["Design"]]])
def test_direct_call_defensively_ignores_invalid_skills(skills):
    result = discovery_summary([{**BASE_TASK, "skills": skills}])
    assert result["sampleSize"] == 1
    assert result["skills"] == []
    assert result["budgets"][0]["mean"] == 100


def test_valid_skills_count_once_per_task_over_http():
    with TestClient(app) as client:
        response = client.post("/forge/discovery-summary", json={"tasks": [
            {**BASE_TASK, "skills": ["Design", "Design"]},
            {**BASE_TASK, "id": "task-b", "budget": 200, "skills": ["Design"]},
        ]})
    assert response.status_code == 200
    result = response.json()
    assert result["sampleSize"] == 2
    assert result["skills"] == [{"label": "Design", "value": 2}]
    assert result["budgets"][0]["mean"] == result["budgets"][0]["median"] == 150
