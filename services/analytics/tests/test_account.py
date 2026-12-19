from decimal import Decimal
from src.account import AccountAnalysisRequest, analyze_account


def test_empty_is_distinct_and_has_no_invented_payment():
    result = analyze_account(AccountAnalysisRequest())
    assert result["state"] == "empty"
    assert result["months"] == result["statistics"] == []


def test_exact_money_and_duplicate_prevention():
    row = {"month": "2026-12", "currency": "PKR", "direction": "outgoing", "amount": "0.30"}
    result = analyze_account(AccountAnalysisRequest(months=[row, row, {**row, "month": "2026-11", "amount": "0.10"}]))
    stat = result["statistics"][0]
    assert Decimal(stat["total"]) == Decimal("0.40")
    assert Decimal(stat["meanMonthly"]) == Decimal("0.20")
    assert Decimal(stat["medianMonthly"]) == Decimal("0.20")
    assert result["quality"]["duplicateMonthlyRows"] == 1


def test_invalid_rows_and_currency_are_not_mixed():
    rows = [{"month": "bad", "amount": "2", "currency": "PKR", "direction": "incoming"},
            {"month": "2026-12", "amount": "NaN", "currency": "PKR", "direction": "incoming"},
            {"month": "2026-12", "amount": "2", "currency": "USD", "direction": "incoming"}]
    result = analyze_account(AccountAnalysisRequest(months=rows))
    assert result["quality"]["invalidMonthlyRows"] == 3
    assert result["statistics"] == []


def test_activity_distribution_and_ratings_remain_separate():
    result = analyze_account(AccountAnalysisRequest(activity=[{"mode": "trove", "count": 3}, {"mode": "forge", "count": 1}],
         ratings=[{"mode": "trove", "direction": "received", "rating": 5, "count": 2}, {"mode": "forge", "direction": "submitted", "rating": 3, "count": 1}]))
    assert [x["percentage"] for x in result["activity"]] == [75, 25]
    assert len(result["ratings"]) == 2
    assert "averageRating" not in result
