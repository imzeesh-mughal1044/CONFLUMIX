"""Development-only allowlist between a Quick Tunnel and the local Safepay webhook."""

from http.client import HTTPConnection
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

ROUTE = "/api/payments/safepay/webhook"
LIMIT = 256 * 1024


class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        if self.path != ROUTE:
            self.send_error(404)
            return
        try:
            size = int(self.headers.get("Content-Length", "-1"))
        except ValueError:
            self.send_error(400)
            return
        if size < 0 or size > LIMIT:
            self.send_error(413)
            return
        body = self.rfile.read(size)
        upstream = HTTPConnection("127.0.0.1", 5000, timeout=8)
        try:
            upstream.request(
                "POST",
                ROUTE,
                body,
                {
                    "Content-Type": "application/json",
                    "X-SFPY-SIGNATURE": self.headers.get("X-SFPY-SIGNATURE", ""),
                },
            )
            response = upstream.getresponse()
            response.read()
            self.send_response(response.status)
        except (OSError, TimeoutError):
            self.send_response(502)
        finally:
            upstream.close()
        self.send_header("Content-Length", "0")
        self.end_headers()

    def do_GET(self):
        self.send_error(404)

    do_HEAD = do_GET
    do_PUT = do_GET
    do_PATCH = do_GET
    do_DELETE = do_GET
    do_OPTIONS = do_GET


if __name__ == "__main__":
    with ThreadingHTTPServer(("127.0.0.1", 5001), Handler) as server:
        print(f"Webhook-only proxy: http://127.0.0.1:5001{ROUTE}", flush=True)
        server.serve_forever()
