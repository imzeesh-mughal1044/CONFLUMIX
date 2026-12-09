from datetime import datetime, timedelta, timezone

from src.promotion_analytics import PromotionAnalysisRequest, promotion_analytics


def _dates() -> tuple[str, str, str]:
    today = datetime.now(timezone(timedelta(hours=5))).date()
    return (today.isoformat(), (today + timedelta(days=1)).isoformat(),
            (today - timedelta(days=1)).isoformat())


def test_empty_promotion_dataset_retains_chart_structure() -> None:
    result = promotion_analytics(PromotionAnalysisRequest(promotions=[], scopes=[], products=[]))
    assert result["status"] == "no_data"
    assert result["summary"]["meanPercent"] is None
    assert sum(point["count"] for point in result["discountDistribution"]) == 0
    assert len(result["calendar"]) == 60
    assert result["performance"]["status"] == "unavailable"


def test_percentage_and_fixed_discount_statistics_are_product_observations() -> None:
    today, tomorrow, _ = _dates()
    promotions = [
        {"id": "a", "name": "Percent", "discount_type": "percentage", "discount_value": 10,
         "start_date": today, "end_date": tomorrow, "enabled": True,
         "created_at": f"{today}T00:00:00Z"},
        {"id": "b", "name": "Fixed", "discount_type": "fixed", "discount_value": 20,
         "start_date": tomorrow, "end_date": tomorrow, "enabled": True,
         "created_at": f"{today}T00:00:00Z"},
    ]
    products = [
        {"id": "one", "title": "Item One", "price": 100, "category_id": "c", "category": "Mobiles", "status": "published"},
        {"id": "two", "title": "Item Two", "price": 200, "category_id": "c", "category": "Mobiles", "status": "published"},
    ]
    scopes = [{"promotion_id": "a", "product_id": "one", "category_id": None},
              {"promotion_id": "a", "product_id": None, "category_id": "c"},
              {"promotion_id": "b", "product_id": "two", "category_id": None}]
    result = promotion_analytics(PromotionAnalysisRequest(promotions=promotions, scopes=scopes, products=products))
    assert result["summary"]["distinctPromotedProducts"] == 2  # Union, not duplicate scope count.
    assert result["summary"]["discountObservations"] == 3
    assert result["summary"]["meanPercent"] == 10
    assert result["categoryDistribution"] == [{"category": "Mobiles", "productCount": 2}]
    assert result["summary"]["active"] == 1
    assert result["summary"]["scheduled"] == 1


def test_disabled_and_expired_do_not_enter_current_price_observations() -> None:
    today, _, yesterday = _dates()
    result = promotion_analytics(PromotionAnalysisRequest(
        promotions=[{"id": "old", "name": "Old", "discount_type": "percentage", "discount_value": 15,
                     "start_date": yesterday, "end_date": yesterday, "enabled": True,
                     "created_at": f"{yesterday}T00:00:00Z"},
                    {"id": "off", "name": "Off", "discount_type": "percentage", "discount_value": 30,
                     "start_date": today, "end_date": today, "enabled": False,
                     "created_at": f"{today}T00:00:00Z"}],
        scopes=[{"promotion_id": "old", "product_id": "p"}, {"promotion_id": "off", "product_id": "p"}],
        products=[{"id": "p", "title": "Item", "price": 100, "category_id": None,
                   "category": "Unknown", "status": "published"}],
    ))
    assert result["summary"]["expired"] == 1
    assert result["summary"]["disabled"] == 1
    assert result["summary"]["discountObservations"] == 0
