"""Server-to-server authentication for the publicly reachable Render free service."""
import os
import secrets

from starlette.responses import JSONResponse


class AnalyticsAccess:
    # Per-process admission bounds, not a distributed quota. The deployment
    # starts one worker. Authorization still happens before reading the body.
    maximum_request_bytes = 16 * 1024 * 1024
    maximum_concurrent_requests = 2
    maximum_body_chunks = 4096

    def __init__(self, app):
        self.app = app
        self.active_requests = 0
        self.key = os.environ.get("ANALYTICS_API_KEY", "")
        self.production = os.environ.get("CONFLUMIX_ENVIRONMENT", "production" if os.environ.get("RENDER") else "development").lower() != "development"
        if self.production and len(self.key) < 32:
            raise RuntimeError("ANALYTICS_API_KEY must contain at least 32 characters outside development.")

    async def __call__(self, scope, receive, send):
        if scope["type"] != "http":
            return await self.app(scope, receive, send)

        async def protected_send(message):
            if message["type"] == "http.response.start":
                message = {**message, "headers": [*message.get("headers", []),
                    (b"cache-control", b"no-store"), (b"x-content-type-options", b"nosniff")]}
            await send(message)

        if scope["path"] == "/health" and scope["method"] == "GET":
            return await self.app(scope, receive, protected_send)
        if self.key:
            headers = dict(scope["headers"])
            supplied = headers.get(b"x-conflumix-analytics-key", b"")
            if not secrets.compare_digest(supplied, self.key.encode("utf-8")):
                await JSONResponse({"detail": "Unauthorized"}, status_code=401)(scope, receive, protected_send)
                return
        if self.active_requests >= self.maximum_concurrent_requests:
            await JSONResponse({"detail": "Analytics capacity is temporarily busy."}, status_code=503,
                               headers={"Retry-After": "2"})(scope, receive, protected_send)
            return
        self.active_requests += 1
        try:
            headers = dict(scope["headers"])
            try:
                declared = int(headers.get(b"content-length", b"0"))
                if declared < 0:
                    raise ValueError()
            except ValueError:
                await JSONResponse({"detail": "Invalid content length."}, status_code=400)(scope, receive, protected_send)
                return
            if declared > self.maximum_request_bytes:
                await JSONResponse({"detail": "Analytical request is too large."}, status_code=413)(scope, receive, protected_send)
                return
            # Validate actual chunks too: Content-Length is not a security bound.
            messages, size = [], 0
            while True:
                message = await receive()
                if message["type"] == "http.disconnect":
                    return
                size += len(message.get("body", b""))
                if size > self.maximum_request_bytes:
                    await JSONResponse({"detail": "Analytical request is too large."}, status_code=413)(scope, receive, protected_send)
                    return
                messages.append(message)
                if len(messages) > self.maximum_body_chunks:
                    await JSONResponse({"detail": "Analytical request has too many chunks."}, status_code=413)(scope, receive, protected_send)
                    return
                if not message.get("more_body", False):
                    break
            index = 0

            async def replay():
                nonlocal index
                if index < len(messages):
                    message = messages[index]
                    index += 1
                    return message
                return await receive()

            await self.app(scope, replay, protected_send)
        finally:
            self.active_requests -= 1
