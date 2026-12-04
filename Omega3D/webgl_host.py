#!/usr/bin/env python3
"""Serve a Unity WebGL build on loopback for local testing.

The build has decompression fallback enabled, so the default is to serve the
.compressed .unityweb/.br bytes as application/octet-stream with no
Content-Encoding. That is exactly what GitHub Pages and itch.io do; it also tests
the same path players use. The current build is gzip-compressed.

  python3 Omega3D/webgl_host.py
  python3 Omega3D/webgl_host.py --root Builds/WebGL-GitHub --port 8787
  python3 Omega3D/webgl_host.py --brotli   # only for servers that add headers

Never bind this to 0.0.0.0; it is a local preview, not a public server.
"""
import argparse
import os
from http.server import SimpleHTTPRequestHandler, ThreadingHTTPServer

EXTRA_TYPES = {
    ".br": "application/octet-stream",
    ".unityweb": "application/octet-stream",
    ".data": "application/octet-stream",
    ".wasm": "application/wasm",
    ".js": "text/javascript; charset=utf-8",
    ".json": "application/json",
}


class Handler(SimpleHTTPRequestHandler):
    extensions_map = {**SimpleHTTPRequestHandler.extensions_map, **EXTRA_TYPES}

    def end_headers(self):
        self.send_header("Cache-Control", "no-store, must-revalidate")
        self.send_header("Access-Control-Allow-Origin", "*")
        # Unity WebGL without threads does not require these, but they make
        # browser SharedArrayBuffer diagnostics quieter if a build enables them.
        self.send_header("Cross-Origin-Opener-Policy", "same-origin")
        self.send_header("Cross-Origin-Embedder-Policy", "require-corp")
        if self.path.split("?", 1)[0].endswith(".br") and self.server.brotli:
            self.send_header("Content-Encoding", "br")
        super().end_headers()

    def log_message(self, fmt, *args):
        print("%s - %s" % (self.address_string(), fmt % args), flush=True)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default="Builds/WebGL", help="directory containing index.html")
    ap.add_argument("--port", type=int, default=8787)
    ap.add_argument("--brotli", action="store_true",
                    help="also send Content-Encoding: br (do not use with fallback builds)")
    args = ap.parse_args()
    root = os.path.abspath(args.root)
    if not os.path.isfile(os.path.join(root, "index.html")):
        raise SystemExit("No index.html under " + root + " (build first, or pass --root).")
    os.chdir(root)
    httpd = ThreadingHTTPServer(("127.0.0.1", args.port), Handler)
    httpd.brotli = args.brotli
    print("Serving %s at http://127.0.0.1:%d/ (Ctrl+C to stop)" % (root, args.port), flush=True)
    try:
        httpd.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        httpd.server_close()


if __name__ == "__main__":
    main()
