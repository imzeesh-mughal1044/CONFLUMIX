"""Bounded computations, never cached authority or database snapshots.

ASP.NET reauthorizes and rereads current source records on every request. The
server-derived account scope and exact input digest isolate outputs. A mutation
changes the next input digest, so the old result cannot answer the changed input.
The outer AnalyticsAccess middleware authenticates before this middleware runs.
"""
import asyncio
import hashlib
import os
import time
from collections import OrderedDict
from uuid import UUID


class AnalyticalResultCache:
    maximum_entries = 32
    maximum_bytes = 4 * 1024 * 1024
    maximum_entry_bytes = 256 * 1024
    maximum_input_bytes = 1024 * 1024
    maximum_pending = 16
    ttl_seconds = 30
    public_paths = frozenset({
        "/v1/trove/browse-analysis", "/v1/trove/product-analysis",
        "/v1/reuse/browse-analysis",
        "/v1/public/mode-insights",
    })

    def __init__(self, app, clock=time.monotonic):
        self.app = app
        self.clock = clock
        self.enabled = os.environ.get("ANALYTICS_RESULT_CACHE_ENABLED", "true").lower() == "true"
        self.entries = OrderedDict()
        self.pending = {}
        self.bytes = 0
        self.generation = 0
        self.hits = self.misses = self.coalesced = 0

    def clear(self):
        self.entries.clear()
        self.bytes = 0
        self.generation += 1

    @staticmethod
    def _observed_cache_call(scope, operation, *args):
        try:
            return operation(*args)
        except Exception:
            scope["conflumix.computation_cache_failure"] = True
            raise

    def _read(self, key):
        entry = self.entries.get(key)
        if entry and entry[0] <= self.clock():
            self.bytes -= len(entry[2])
            del self.entries[key]
            return None
        if entry:
            self.entries.move_to_end(key)
        return entry

    def _write(self, key, headers, body):
        if len(body) > min(self.maximum_entry_bytes, self.maximum_bytes):
            return
        old = self.entries.pop(key, None)
        if old:
            self.bytes -= len(old[2])
        while self.entries and (len(self.entries) >= self.maximum_entries or self.bytes + len(body) > self.maximum_bytes):
            _, old = self.entries.popitem(last=False)
            self.bytes -= len(old[2])
        if self.maximum_entries > 0:
            self.entries[key] = (self.clock() + self.ttl_seconds, headers, body)
            self.bytes += len(body)

    @staticmethod
    async def _deliver(entry, send, state):
        _, headers, body = entry
        await send({"type": "http.response.start", "status": 200,
                    "headers": [*headers, (b"x-conflumix-computation-cache", state)]})
        await send({"type": "http.response.body", "body": body})

    async def __call__(self, scope, receive, send):
        if not self.enabled or scope["type"] != "http" or scope["method"] != "POST":
            return await self.app(scope, receive, send)
        headers = dict(scope["headers"])
        try:
            owner = headers.get(b"x-conflumix-analytics-scope", b"").decode("ascii")
        except UnicodeDecodeError:
            return await self.app(scope, receive, send)
        if owner == "public":
            if scope["path"] not in self.public_paths:
                return await self.app(scope, receive, send)
        else:
            try:
                owner = str(UUID(owner))
            except ValueError:
                return await self.app(scope, receive, send)
        messages, size, digest = [], 0, hashlib.sha256()
        while True:
            message = await receive()
            messages.append(message)
            if message["type"] == "http.disconnect":
                break
            data = message.get("body", b"")
            size += len(data)
            digest.update(data)
            if not message.get("more_body", False):
                break
        position = 0

        async def replay():
            nonlocal position
            if position < len(messages):
                message = messages[position]
                position += 1
                return message
            return await receive()

        if size > self.maximum_input_bytes:
            return await self.app(scope, replay, send)
        key = (scope["path"], owner, digest.digest())
        if entry := self._observed_cache_call(scope, self._read, key):
            scope["conflumix.computation_cache"] = "hit"
            self.hits += 1
            return await self._deliver(entry, send, b"hit")
        if pending := self.pending.get(key):
            scope["conflumix.computation_cache"] = "coalesced"
            self.coalesced += 1
            if entry := await asyncio.shield(pending):
                return await self._deliver(entry, send, b"coalesced")
        if len(self.pending) >= self.maximum_pending:
            return await self.app(scope, replay, send)
        self.misses += 1
        scope["conflumix.computation_cache"] = "miss"
        future = asyncio.get_running_loop().create_future()
        self.pending[key] = future
        generation = self.generation
        start, bodies, captured = None, [], 0

        async def capture(message):
            nonlocal start, captured
            if message["type"] == "http.response.start":
                start = message
            if message["type"] == "http.response.body":
                data = message.get("body", b"")
                captured += len(data)
                if captured <= self.maximum_entry_bytes:
                    bodies.append(data)
                else:
                    bodies.clear()
            await send(message)

        try:
            await self.app(scope, replay, capture)
            response_headers = start.get("headers", []) if start else []
            content_type = dict(response_headers).get(b"content-type", b"")
            if (start and start["status"] == 200 and captured <= self.maximum_entry_bytes
                    and content_type.startswith(b"application/json")
                    and b"set-cookie" not in dict(response_headers) and generation == self.generation):
                self._observed_cache_call(scope, self._write, key, response_headers, b"".join(bodies))
                future.set_result(self._observed_cache_call(scope, self._read, key))
            else:
                future.set_result(None)
        finally:
            if not future.done():
                future.set_result(None)
            if self.pending.get(key) is future:
                del self.pending[key]
