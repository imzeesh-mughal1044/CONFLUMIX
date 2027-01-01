"""Privacy-conscious per-request process observations; no input/header logging."""
import json
import logging
import re
import time
from uuid import uuid4
from datetime import datetime, timezone


def _code(value, maximum=100):
    return value if isinstance(value, str) and len(value) <= maximum and re.fullmatch(r"[A-Za-z0-9_.-]+", value) else "unclassified"


class SafeLibraryFormatter(logging.Formatter):
    """Dependency metadata only: no getMessage(), args, traceback or request URL."""
    def format(self, record):
        return json.dumps({"utc": datetime.now(timezone.utc).isoformat(), "service": "analytics",
                           "component": _code(record.name), "severity": record.levelname,
                           "event": "library_log", "error_category":
                           _code(record.exc_info[0].__name__) if record.exc_info and record.exc_info[0] else None})


def configure_library_logging():
    logging.captureWarnings(True)
    handler = logging.StreamHandler()
    handler.setFormatter(SafeLibraryFormatter())
    # Uvicorn configures handlers before importing the application. Replace those
    # raw access/traceback handlers at that boundary, including the root fallback.
    logging.getLogger().handlers[:] = [handler]
    for name in ("uvicorn", "uvicorn.error", "uvicorn.access", "fastapi", "starlette", "httpx", "httpcore", "asyncio"):
        target = logging.getLogger(name)
        target.handlers[:] = [handler]
        target.propagate = False


class AnalyticsTelemetry:
    def __init__(self, app, logger=None):
        self.app = app
        self.logger = logger or logging.getLogger("conflumix.analytics")
        if logger is None and not self.logger.handlers:
            handler = logging.StreamHandler()
            handler.setFormatter(logging.Formatter("%(message)s"))
            self.logger.addHandler(handler)
            self.logger.propagate = False
            self.logger.setLevel(logging.INFO)

    async def __call__(self, scope, receive, send):
        if scope["type"] != "http":
            return await self.app(scope, receive, send)
        started, cpu = time.perf_counter(), time.process_time()
        status, category = 500, None
        supplied = dict(scope.get("headers", [])).get(b"x-conflumix-request-id", b"")
        reference = supplied.decode("ascii") if re.fullmatch(b"[0-9a-f]{32}", supplied) else uuid4().hex

        async def observed_send(message):
            nonlocal status
            if message["type"] == "http.response.start":
                status = message["status"]
                duration = 1000 * (time.perf_counter() - started)
                message = {**message, "headers": [*message.get("headers", []),
                           (b"x-conflumix-request-id", reference.encode("ascii")),
                           (b"server-timing", f"analytics;dur={duration:.2f}".encode("ascii"))]}
            await send(message)
        try:
            await self.app(scope, receive, observed_send)
        except BaseException as error:
            category = _code(type(error).__name__)
            raise
        finally:
            route = getattr(scope.get("route"), "path", "unmatched")
            if not isinstance(route, str) or not re.fullmatch(r"[A-Za-z0-9_/{}/.:-]{1,256}", route):
                route = "unmatched"
            cache_state = scope.get("conflumix.computation_cache", "not_eligible")
            if cache_state not in {"hit", "miss", "coalesced", "not_eligible"}:
                cache_state = "unclassified"
            self.logger.log(logging.ERROR if category or status >= 500 else logging.WARNING if status >= 400 else logging.INFO, json.dumps({
                "event": "analytics_request", "utc": datetime.now(timezone.utc).isoformat(),
                "service": "analytics", "component": "request", "request_id": reference,
                "route": route, "method": scope["method"] if scope["method"] in {"GET", "HEAD", "POST", "PUT", "PATCH", "DELETE", "OPTIONS"} else "OTHER", "status": status,
                "elapsed_ms": round(1000 * (time.perf_counter() - started), 3),
                "process_cpu_delta_seconds": round(time.process_time() - cpu, 6),
                "error_category": category,
                "computation_cache": cache_state,
                "computation_cache_failure": scope.get("conflumix.computation_cache_failure") is True,
            }, separators=(",", ":")))
