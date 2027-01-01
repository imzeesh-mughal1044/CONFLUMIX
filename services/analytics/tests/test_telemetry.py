import asyncio
import json
from types import SimpleNamespace

import pytest

from src.telemetry import AnalyticsTelemetry


@pytest.mark.parametrize("status", [200, 401, 403, 413, 429, 503])
def test_telemetry_records_status_and_template_without_private_payload(status):
    class Logger:
        def log(self, level, message):
            self.value = json.loads(message)

    logger = Logger()
    sent = []

    async def app(scope, receive, send):
        await send({"type": "http.response.start", "status": status, "headers": []})
        await send({"type": "http.response.body", "body": b"private-result"})

    async def send(message):
        sent.append(message)

    scope = {"type": "http", "method": "POST", "path": "/private-account",
             "query_string": b"secret=private-query", "headers": [(b"authorization", b"Bearer private-token")],
             "route": SimpleNamespace(path="/compute/{account}")}
    asyncio.run(AnalyticsTelemetry(app, logger)(scope, None, send))
    assert logger.value["route"] == "/compute/{account}"
    assert logger.value["status"] == status
    assert logger.value["elapsed_ms"] >= 0
    assert logger.value["process_cpu_delta_seconds"] >= 0
    assert not any(value in json.dumps(logger.value) for value in ["private-account", "private-query", "private-token", "private-result"])
    assert dict(sent[0]["headers"])[b"server-timing"].startswith(b"analytics;dur=")


def test_exception_category_only_and_propagation():
    class Logger:
        def log(self, level, value):
            self.value = json.loads(value)

    async def app(*args):
        raise ValueError("private database/password content")

    logger = Logger()
    with pytest.raises(ValueError):
        asyncio.run(AnalyticsTelemetry(app, logger)({"type": "http", "method": "POST"}, None, None))
    assert logger.value["status"] == 500
    assert logger.value["error_category"] == "ValueError"
    assert "password" not in json.dumps(logger.value)


@pytest.mark.parametrize("supplied", [b"a"*32, b"forged\r\nprivate-token", b"a"*10000])
def test_correlation_is_bounded_propagated_and_log_injection_is_not_possible(supplied):
    class Logger:
        def log(self, level, value):
            self.value = json.loads(value)
    logger, sent = Logger(), []
    async def app(scope, receive, send):
        await send({"type": "http.response.start", "status": 200, "headers": []})
    async def send(message):
        sent.append(message)
    scope = {"type": "http", "method": "GET", "headers": [(b"x-conflumix-request-id", supplied)],
             "route": SimpleNamespace(path="/bad\r\nprivate-path"), "conflumix.computation_cache": "private-value"}
    asyncio.run(AnalyticsTelemetry(app, logger)(scope, None, send))
    reference = dict(sent[0]["headers"])[b"x-conflumix-request-id"].decode()
    assert len(reference) == 32 and all(c in "0123456789abcdef" for c in reference)
    assert logger.value["request_id"] == reference and logger.value["route"] == "unmatched"
    assert "private" not in json.dumps(logger.value)
    if supplied == b"a"*32:
        assert reference == "a"*32
