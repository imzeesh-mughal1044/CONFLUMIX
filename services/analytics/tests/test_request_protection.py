import asyncio
import pytest

from src.access import AnalyticsAccess


@pytest.mark.parametrize("declared,status", [(b"9", 413), (b"-1", 400), (b"invalid", 400)])
def test_invalid_or_oversized_declared_body_is_rejected_before_read(monkeypatch, declared, status):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", "development")
    monkeypatch.delenv("ANALYTICS_API_KEY", raising=False)

    async def scenario():
        sent = []

        async def never(*args):
            raise AssertionError("Rejected declaration must not be processed")

        async def send(message):
            sent.append(message)

        middleware = AnalyticsAccess(never)
        middleware.maximum_request_bytes = 8
        await middleware({"type": "http", "method": "POST", "path": "/compute", "headers": [(b"content-length", declared)]}, never, send)
        assert sent[0]["status"] == status
        assert middleware.active_requests == 0

    asyncio.run(scenario())


def test_tiny_chunks_cannot_make_the_replay_buffer_unbounded(monkeypatch):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", "development")
    monkeypatch.delenv("ANALYTICS_API_KEY", raising=False)

    async def scenario():
        sent = []

        async def never(*args):
            raise AssertionError("Excessive chunks must not reach the application")

        async def receive():
            return {"type": "http.request", "body": b"", "more_body": True}

        async def send(message):
            sent.append(message)

        middleware = AnalyticsAccess(never)
        middleware.maximum_body_chunks = 2
        await middleware({"type": "http", "method": "POST", "path": "/compute", "headers": []}, receive, send)
        assert sent[0]["status"] == 413
        assert middleware.active_requests == 0

    asyncio.run(scenario())


def test_chunked_payload_cannot_bypass_bound(monkeypatch):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", "development")
    monkeypatch.delenv("ANALYTICS_API_KEY", raising=False)

    async def scenario():
        called, sent = [], []

        async def downstream(scope, receive, send):
            called.append(True)

        middleware = AnalyticsAccess(downstream)
        middleware.maximum_request_bytes = 8
        chunks = iter([{"type": "http.request", "body": b"12345", "more_body": True},
                       {"type": "http.request", "body": b"6789", "more_body": False}])

        async def receive():
            return next(chunks)

        async def send(message):
            sent.append(message)

        await middleware({"type": "http", "method": "POST", "path": "/compute", "headers": []}, receive, send)
        assert not called
        assert sent[0]["status"] == 413
        assert middleware.active_requests == 0
        assert (b"cache-control", b"no-store") in sent[0]["headers"]

    asyncio.run(scenario())


def test_capacity_is_bounded_but_health_stays_available(monkeypatch):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", "development")
    monkeypatch.delenv("ANALYTICS_API_KEY", raising=False)

    async def scenario():
        release = asyncio.Event()

        async def downstream(scope, receive, send):
            if scope["path"] != "/health":
                await release.wait()
            await send({"type": "http.response.start", "status": 200, "headers": []})
            await send({"type": "http.response.body", "body": b"{}"})

        middleware = AnalyticsAccess(downstream)

        async def call(route):
            sent = []

            async def receive():
                return {"type": "http.request", "body": b"", "more_body": False}

            async def send(message):
                sent.append(message)

            await middleware({"type": "http", "method": "GET" if route == "/health" else "POST", "path": route, "headers": []}, receive, send)
            return sent

        first = asyncio.create_task(call("/one"))
        second = asyncio.create_task(call("/two"))
        await asyncio.sleep(0)
        busy = await call("/three")
        assert busy[0]["status"] == 503
        assert (b"Retry-After", b"2") in busy[0]["headers"] or (b"retry-after", b"2") in busy[0]["headers"]
        assert (await call("/health"))[0]["status"] == 200
        release.set()
        assert (await first)[0]["status"] == 200
        assert (await second)[0]["status"] == 200
        assert middleware.active_requests == 0

    asyncio.run(scenario())


def test_key_rejection_does_not_consume_body_or_admission(monkeypatch):
    monkeypatch.setenv("CONFLUMIX_ENVIRONMENT", "production")
    monkeypatch.setenv("ANALYTICS_API_KEY", "isolated-test-key-012345678901234567890")

    async def scenario():
        sent = []

        async def never(*args):
            raise AssertionError("Unauthorized traffic must not reach body processing")

        async def send(message):
            sent.append(message)

        middleware = AnalyticsAccess(never)
        await middleware({"type": "http", "method": "POST", "path": "/compute", "headers": []}, never, send)
        assert sent[0]["status"] == 401
        assert middleware.active_requests == 0

    asyncio.run(scenario())
