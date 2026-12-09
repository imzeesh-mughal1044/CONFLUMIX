from src.discovery import discovery_summary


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
