import asyncio
import json
import pytest

from src.access import AnalyticsAccess
from src.result_cache import AnalyticalResultCache

A = b"11111111-1111-4111-8111-111111111111"
B = b"22222222-2222-4222-8222-222222222222"


def test_cold_warm_content_change_and_account_isolation():
    async def scenario():
        calls = []
        async def app(scope, receive, send):
            payload = json.loads((await receive())["body"])
            calls.append(payload)
            body = json.dumps({"sum": sum(payload["values"])}).encode()
            await send({"type": "http.response.start", "status": 200, "headers": [(b"content-type", b"application/json")]})
            await send({"type": "http.response.body", "body": body})
        cache = AnalyticalResultCache(app)
        async def read(owner=A, values=(1, 2)):
            sent = []
            async def receive(): return {"type": "http.request", "body": json.dumps({"values": values}).encode()}
            async def send(message): sent.append(message)
            await cache({"type": "http", "method": "POST", "path": "/v1/private", "headers": [(b"x-conflumix-analytics-scope", owner)]}, receive, send)
            return sent[-1]["body"]
        assert await read() == await read() == b'{"sum": 3}'
        assert len(calls) == 1
        assert await read(B) == b'{"sum": 3}'
        assert len(calls) == 2  # Identical data never shares a private account entry.
        assert await read(A, (1, 2, 3)) == b'{"sum": 6}'
        assert len(calls) == 3  # Fresh source mutation changes digest immediately.
        cache.clear()
        await read()
        assert len(calls) == 4 and cache.hits == 1
    asyncio.run(scenario())


def test_expiry_lru_memory_and_large_entry_bounds():
    now = [0.0]
    cache = AnalyticalResultCache(None, clock=lambda: now[0])
    cache.maximum_entries, cache.maximum_bytes, cache.maximum_entry_bytes = 2, 6, 4
    cache._write("a", [], b"aa")
    cache._write("b", [], b"bb")
    assert cache._read("a")
    cache._write("c", [], b"cc")
    assert not cache._read("b") and cache.bytes == 4
    cache._write("oversized", [], b"12345")
    assert not cache._read("oversized")
    now[0] = 31
    assert not cache._read("a") and cache.bytes == 2
    cache.clear()
    assert cache.bytes == 0 and not cache.entries


@pytest.mark.parametrize("owner,path,expected", [(b"public", "/v1/private", 2), (b"invalid", "/v1/private", 2), (b"public", "/v1/trove/browse-analysis", 1), (b"public", "/v1/reuse/browse-analysis", 1)])
def test_unscoped_private_reads_are_never_cached(owner, path, expected):
    async def scenario():
        calls = []
        async def app(scope, receive, send):
            calls.append(1)
            await send({"type": "http.response.start", "status": 200, "headers": [(b"content-type", b"application/json")]})
            await send({"type": "http.response.body", "body": b"{}"})
        cache = AnalyticalResultCache(app)
        for _ in range(2):
            async def receive(): return {"type": "http.request", "body": b"{}"}
            async def send(message): pass
            await cache({"type": "http", "method": "POST", "path": path, "headers": [(b"x-conflumix-analytics-scope", owner)]}, receive, send)
        assert len(calls) == expected
    asyncio.run(scenario())


def test_authorization_runs_before_any_cache_lookup(monkeypatch):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", "production")
    monkeypatch.setenv("ANALYTICS_API_KEY", "fixture-only-key-01234567890123456789")
    async def scenario():
        async def never(*args): raise AssertionError("Unauthorized request reached cache/application")
        cache = AnalyticalResultCache(never)
        app = AnalyticsAccess(cache)
        sent = []
        async def send(message): sent.append(message)
        await app({"type": "http", "method": "POST", "path": "/v1/private", "headers": []}, never, send)
        assert sent[0]["status"] == 401 and cache.hits == cache.misses == 0
    asyncio.run(scenario())


def test_singleflight_deduplicates_concurrent_computation():
    async def scenario():
        started, release, calls = asyncio.Event(), asyncio.Event(), []
        async def app(scope, receive, send):
            calls.append(1)
            started.set()
            await release.wait()
            await send({"type": "http.response.start", "status": 200, "headers": [(b"content-type", b"application/json")]})
            await send({"type": "http.response.body", "body": b"{}"})
        cache = AnalyticalResultCache(app)
        async def read():
            async def receive(): return {"type": "http.request", "body": b"{}"}
            async def send(message): pass
            await cache({"type": "http", "method": "POST", "path": "/v1/private", "headers": [(b"x-conflumix-analytics-scope", A)]}, receive, send)
        first = asyncio.create_task(read())
        await started.wait()
        second = asyncio.create_task(read())
        await asyncio.sleep(0)
        release.set()
        await asyncio.gather(first, second)
        assert len(calls) == 1 and cache.coalesced == 1 and not cache.pending
    asyncio.run(scenario())


@pytest.mark.parametrize("status", [401, 422, 500, 503])
def test_failures_are_never_cached(status):
    async def scenario():
        async def app(scope, receive, send):
            await send({"type": "http.response.start", "status": status, "headers": [(b"content-type", b"application/json")]})
            await send({"type": "http.response.body", "body": b"{}"})
        cache = AnalyticalResultCache(app)
        async def receive(): return {"type": "http.request", "body": b"{}"}
        async def send(message): pass
        await cache({"type": "http", "method": "POST", "path": "/v1/private", "headers": [(b"x-conflumix-analytics-scope", A)]}, receive, send)
        assert not cache.entries and not cache.pending
    asyncio.run(scenario())
