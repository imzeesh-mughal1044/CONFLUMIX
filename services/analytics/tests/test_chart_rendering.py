"""PNG contracts and exact plotted data, without installing an image decoder."""
import base64
import importlib.util
import struct
import zlib

import numpy as np
import pytest

from src import charts
from src.academic_charts import PercentileBox
from src.trove import BrowseRequest, ProductRequest, browse_analytics, product_analytics
from src.seller_dashboard import SellerDashboardRequest, seller_dashboard_analytics


def verify_png(uri, dimensions):
    image = base64.b64decode(uri.removeprefix("data:image/png;base64,"), validate=True)
    assert image[:8] == b"\x89PNG\r\n\x1a\n"
    assert struct.unpack(">II", image[16:24]) == dimensions
    offset, compressed, kinds = 8, bytearray(), []
    while offset < len(image):
        length = int.from_bytes(image[offset:offset + 4], "big")
        kind = image[offset + 4:offset + 8]
        chunk = image[offset + 8:offset + 8 + length]
        assert zlib.crc32(kind + chunk) == int.from_bytes(image[offset + 8 + length:offset + 12 + length], "big")
        if kind == b"IDAT":
            compressed.extend(chunk)
        kinds.append(kind)
        offset += 12 + length
    assert kinds[0] == b"IHDR" and kinds[-1] == b"IEND"
    pixels = zlib.decompress(compressed)
    assert len(set(pixels)) > 16  # Actual painted content, not an empty image.


@pytest.mark.parametrize("values,bins", [([10, 20, 30, 40], 3), ([0, 0, 0], 3),
    ([100], 1), ([1, 2, 3, 4, 100000], 10)])
def test_histogram_preserves_numpy_counts_and_edges(values, bins):
    figure = charts.histogram(values, bins, "Distribution", "PKR", "Observations")
    counts, edges = np.histogram(values, bins=bins)
    assert figure.raw_series[0][0] == [(int(n), float(a), float(b)) for n, a, b in zip(counts, edges[:-1], edges[1:])]
    assert sum(point[0] for point in figure.raw_series[0][0]) == len(values)
    assert 'stroke:white;stroke-width:1' in figure.render(is_unicode=True)
    verify_png(charts.data_uri(figure), (832, 442))


def test_all_seven_production_chart_contracts_and_determinism():
    browse_payload = BrowseRequest(records=[dict(id=str(i), price=10 + i, category="Books & <Audio>", available=i % 2 == 0) for i in range(8)])
    browse = browse_analytics(browse_payload)
    assert browse == browse_analytics(browse_payload)
    verify_png(browse["charts"]["priceHistogram"], (832, 416))
    verify_png(browse["charts"]["categoryAvailability"], (832, 442))
    product = product_analytics(ProductRequest(product_id="fixture", ratings=[1, 2, 3, 4, 5]))
    verify_png(product["ratingDistributionChart"], (754, 403))
    payload = SellerDashboardRequest(orders=[
        dict(id="a", status="completed", total=100, placed_at="2026-12-01T00:00:00Z"),
        dict(id="b", status="cancelled", total=50, placed_at="2026-12-08T00:00:00Z")],
        items=[dict(id="i", order_id="a", category="Books", quantity=2)])
    dashboard = seller_dashboard_analytics(payload)
    assert dashboard == seller_dashboard_analytics(payload)
    for key, size in {"weeklyOrderValue": (936, 442), "orderStatus": (676, 494),
                      "categorySales": (936, 494), "orderValueHistogram": (832, 442)}.items():
        verify_png(dashboard["charts"][key], size)


def test_labels_are_text_not_svg_resources():
    figure = charts.bars(['<image href="file:///private"/> & <script>bad()</script>'], [2], "Title", "Category", "Count")
    svg = figure.render(is_unicode=True)
    assert "<image" not in svg and "<script" not in svg
    assert "&lt;image" in svg and "&amp;" in svg
    assert 'style="text-anchor:start"' in svg
    assert "https://" not in svg and "http://kozea" not in svg
    verify_png(charts.data_uri(figure), (832, 442))


def test_no_pillow_matplotlib_or_seaborn_in_clean_supported_environment():
    # Deliberately fails if a future manifest silently reintroduces the old chain.
    for module in ("PIL", "matplotlib", "seaborn"):
        assert importlib.util.find_spec(module) is None


@pytest.mark.parametrize("values", [[1], [1, 2, 3, 4], [1, 2, 3, 4, 100], [0, 0, 0, 0, 100]])
def test_academic_box_preserves_linear_percentiles_and_outliers(values):
    points, outliers = PercentileBox._box_points(values)
    assert points[2:5] == tuple(np.percentile(values, [25, 50, 75], method="linear"))
    q1, _, q3 = points[2:5]
    expected = [v for v in values if v < q1 - 1.5 * (q3 - q1) or v > q3 + 1.5 * (q3 - q1)]
    assert outliers == expected


def test_empty_charts_remain_unavailable():
    assert browse_analytics(BrowseRequest())["charts"] is None
    assert product_analytics(ProductRequest(product_id="empty"))["ratingDistributionChart"] is None
    assert all(value is None for value in seller_dashboard_analytics(SellerDashboardRequest())["charts"].values())
