"""Privacy-conscious per-request process observations; no input/header logging."""
import json
import logging
import time
from datetime import datetime, timezone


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

        async def observed_send(message):
            nonlocal status
            if message["type"] == "http.response.start":
                status = message["status"]
                duration = 1000 * (time.perf_counter() - started)
                message = {**message, "headers": [*message.get("headers", []),
                           (b"server-timing", f"analytics;dur={duration:.2f}".encode("ascii"))]}
            await send(message)
        try:
            await self.app(scope, receive, observed_send)
        except BaseException as error:
            category = type(error).__name__
            raise
        finally:
            route = getattr(scope.get("route"), "path", "unmatched")
            self.logger.info(json.dumps({
                "event": "analytics_request", "utc": datetime.now(timezone.utc).isoformat(),
                "route": route, "method": scope["method"] if scope["method"] in {"GET", "HEAD", "POST", "PUT", "PATCH", "DELETE", "OPTIONS"} else "OTHER", "status": status,
                "elapsed_ms": round(1000 * (time.perf_counter() - started), 3),
                "process_cpu_delta_seconds": round(time.process_time() - cpu, 6),
                "error_category": category,
                "computation_cache": scope.get("conflumix.computation_cache", "not_eligible"),
            }, separators=(",", ":")))
