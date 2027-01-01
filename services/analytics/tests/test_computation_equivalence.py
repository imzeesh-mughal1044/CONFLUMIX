"""Actual analytical functions, not a surrogate sum cache fixture."""
import asyncio
import json

import pytest

from src.result_cache import AnalyticalResultCache
from src.trove import BrowseRequest, browse_analytics
from src.reuse_browse import ReuseBrowseRequest, analyze_reuse_browse
from src.haven import HavenDashboardRequest, dashboard
from src.publisher import publisher_summary


CASES = [
    ("trove", lambda value: browse_analytics(BrowseRequest.model_validate(value)),
     {"records": [{"id": str(i), "price": 100 + i * 0.25, "category": "Books", "available": i % 3 != 0} for i in range(24)]}),
    ("reuse", lambda value: analyze_reuse_browse(ReuseBrowseRequest.model_validate(value)),
     {"items": [{"id": str(i), "askingPrice": 100 + i * 0.25, "currency": "PKR"} for i in range(24)]}),
    ("forge", lambda value: publisher_summary(value["tasks"]),
     {"tasks": [{"id": str(i), "status": "published", "publishedAt": "2026-12-01T00:00:00Z", "proposalCount": i % 3} for i in range(24)]}),
    ("haven", lambda value: dashboard(HavenDashboardRequest.model_validate(value)),
     {"resources": [{"id": str(i), "category": "c1", "categoryName": "Books", "unit": "item", "total": 10, "available": 6, "status": "active", "createdAt": "2026-12-01T00:00:00Z"} for i in range(24)]}),
]


async def scenario(name, calculate, payload):
    calls = []

    async def app(scope, receive, send):
        calls.append(1)
        value = calculate(json.loads((await receive())["body"]))
        await send({"type": "http.response.start", "status": 200, "headers": [(b"content-type", b"application/json")]})
        await send({"type": "http.response.body", "body": json.dumps(value, allow_nan=False).encode()})

    cache = AnalyticalResultCache(app)

    async def read():
        sent = []

        async def receive():
            return {"type": "http.request", "body": json.dumps(payload).encode()}

        async def send(message):
            sent.append(message)

        await cache({"type": "http", "method": "POST", "path": "/fixture/" + name,
                     "headers": [(b"x-conflumix-analytics-scope", b"11111111-1111-4111-8111-111111111111")]}, receive, send)
        return json.loads(sent[-1]["body"])

    direct = calculate(payload)
    cold, warm = await read(), await read()
    assert direct == cold == warm
    assert len(calls) == 1 and cache.hits == 1
    cache.clear()
    assert await read() == direct and len(calls) == 2
    return cache, read


@pytest.mark.parametrize("name,calculate,payload", CASES, ids=[case[0] for case in CASES])
def test_exact_all_field_and_chart_equivalence(name, calculate, payload):
    asyncio.run(scenario(name, calculate, payload))
