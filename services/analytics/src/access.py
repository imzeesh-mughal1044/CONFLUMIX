"""Server-to-server authentication for the publicly reachable Render free service."""
import os
import secrets

from starlette.responses import JSONResponse


class AnalyticsAccess:
    def __init__(self, app):
        self.app = app
        self.key = os.environ.get("ANALYTICS_API_KEY", "")
        self.production = os.environ.get("CONFLUMIX_ENVIRONMENT", "production" if os.environ.get("RENDER") else "development").lower() != "development"
        if self.production and len(self.key) < 32:
            raise RuntimeError("ANALYTICS_API_KEY must contain at least 32 characters outside development.")

    async def __call__(self, scope, receive, send):
        if scope["type"] == "http" and scope["path"] != "/health" and self.key:
            headers = dict(scope["headers"])
            supplied = headers.get(b"x-conflumix-analytics-key", b"")
            if not secrets.compare_digest(supplied, self.key.encode("utf-8")):
                await JSONResponse({"detail": "Unauthorized"}, status_code=401)(scope, receive, send)
                return
        await self.app(scope, receive, send)
