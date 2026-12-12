from src.reuse_browse import BrowseItem, ReuseBrowseRequest, analyze_reuse_browse


def test_browse_uses_full_set_and_valid_pkr_prices():
    result = analyze_reuse_browse(ReuseBrowseRequest(items=[
        BrowseItem(id="a", askingPrice=100, currency="PKR"),
        BrowseItem(id="b", askingPrice=300, currency="PKR"),
        BrowseItem(id="b", askingPrice=300, currency="PKR"),
        BrowseItem(id="c", askingPrice=900, currency="USD"),
        BrowseItem(id="d", askingPrice=-5, currency="PKR"),
    ]))
    assert result["count"] == 4
    assert result["validPriceCount"] == 2
    assert result["meanAskingPrice"] == 200
    assert result["medianAskingPrice"] == 200


def test_empty_and_invalid_price_states_are_distinct():
    empty = analyze_reuse_browse(ReuseBrowseRequest())
    invalid = analyze_reuse_browse(ReuseBrowseRequest(items=[
        BrowseItem(id="a", askingPrice=None, currency="PKR"),
        BrowseItem(id="b", askingPrice=2, currency="USD"),
    ]))
    assert empty["status"] == "no_data" and empty["count"] == 0
    assert invalid["status"] == "insufficient_data" and invalid["count"] == 2
    assert invalid["meanAskingPrice"] is None


def test_single_repeated_and_decimal_prices():
    one = analyze_reuse_browse(ReuseBrowseRequest(items=[BrowseItem(id="a", askingPrice=99.95)]))
    repeated = analyze_reuse_browse(ReuseBrowseRequest(items=[
        BrowseItem(id="a", askingPrice=0.1), BrowseItem(id="b", askingPrice=0.2),
        BrowseItem(id="c", askingPrice=0.2),
    ]))
    assert one["meanAskingPrice"] == one["medianAskingPrice"] == 99.95
    assert repeated["meanAskingPrice"] == 0.17
    assert repeated["medianAskingPrice"] == 0.2
