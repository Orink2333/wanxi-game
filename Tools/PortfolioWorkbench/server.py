"""Loopback-only art browser, media previews and a user-initiated Git uploader."""

import argparse
import functools
import json
import re
import secrets
import shutil
import subprocess
import tempfile
import threading
import uuid
import webbrowser
from http import HTTPStatus
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from urllib.parse import quote, urlsplit

from catalog import GROUPS, media_type, scan
from publishing import REPOSITORY, WINDOW_FLAGS, upload

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
STATIC = {"/": ("index.html", "text/html"), "/styles.css": ("styles.css", "text/css"),
          "/app.js": ("app.js", "text/javascript")}
POLICY = "default-src 'self'; img-src 'self' data:; media-src 'self'; style-src 'self'; frame-ancestors 'none'; base-uri 'none'"


class Workbench(ThreadingHTTPServer):
    daemon_threads = True

    def __init__(self, port, poster_dir):
        super().__init__(("127.0.0.1", port), Handler)
        self.origin = f"http://127.0.0.1:{self.server_port}"
        self.token = secrets.token_urlsafe(32)
        self.lock = threading.Lock()
        self.assets, self.issues = scan(PROJECT)
        self.jobs = {}
        self.poster_dir = poster_dir
        self.poster_slots = threading.BoundedSemaphore(3)
        bundled = PROJECT / "Tools/Video/packages/imageio_ffmpeg/binaries"
        self.ffmpeg = next(iter(bundled.glob("ffmpeg*.exe")), None) or shutil.which("ffmpeg")

    def lookup(self, asset_id):
        asset = self.assets.get(asset_id)
        if not asset:
            return None, None
        path = (PROJECT / asset["path"]).resolve()
        if not path.is_relative_to(PROJECT) or not path.is_file():
            return None, None
        return asset, path

    def make_poster(self, asset, path):
        if not self.ffmpeg or asset["preview"] != "video":
            return None
        cache = self.poster_dir / f'{asset["id"]}-{int(asset["modified"])}.jpg'
        with self.poster_slots:
            if cache.is_file():
                return cache
            draft = cache.with_name(f"{uuid.uuid4().hex}.jpg")
            try:
                result = subprocess.run(
                    [str(self.ffmpeg), "-hide_banner", "-loglevel", "error", "-nostdin",
                     "-ss", "0.2", "-i", str(path), "-frames:v", "1", "-vf",
                     "scale=480:-2", "-q:v", "5", "-y", str(draft)],
                    stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL, timeout=15,
                    creationflags=WINDOW_FLAGS,
                )
                if result.returncode == 0 and draft.is_file():
                    draft.replace(cache)
                    return cache
            except (OSError, subprocess.TimeoutExpired):
                return None
            finally:
                draft.unlink(missing_ok=True)
        return None

    def start_upload(self, ids):
        if not isinstance(ids, list) or not ids or not all(isinstance(i, str) for i in ids):
            raise ValueError("请先勾选要上传的文件。")
        job = uuid.uuid4().hex
        with self.lock:
            if any(value["state"] == "running" for value in self.jobs.values()):
                raise ValueError("已有一批素材正在上传。")
            keys = list(dict.fromkeys(ids))
            if not all(key in self.assets for key in keys):
                raise ValueError("素材清单已变动，请刷新后重新选择。")
            assets = [self.assets[key] for key in keys]
            self.jobs[job] = {"state": "running", "message": "正在准备上传"}

        def update(message):
            with self.lock:
                self.jobs[job] = {"state": "running", "message": message}

        def run():
            try:
                result = upload(PROJECT, assets, update)
                status = {"state": "done", "message": "素材已上传到新分支", **result}
            except (RuntimeError, OSError) as exc:
                status = {"state": "error", "message": str(exc)}
            except Exception:
                status = {"state": "error", "message": "上传遇到意外错误，请刷新清单后重试。"}
            with self.lock:
                self.jobs[job] = status

        threading.Thread(target=run, daemon=True).start()
        return job


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass

    def allowed_host(self):
        return self.headers.get("Host") == self.server.origin.removeprefix("http://")

    def headers_for(self, status, mime, length, *, policy=POLICY, cache="no-store"):
        self.send_response(status)
        self.send_header("Content-Type", mime)
        self.send_header("Content-Length", str(length))
        self.send_header("X-Content-Type-Options", "nosniff")
        self.send_header("Content-Security-Policy", policy)
        self.send_header("Referrer-Policy", "no-referrer")
        self.send_header("Cache-Control", cache)

    def json_response(self, data, status=HTTPStatus.OK):
        body = json.dumps(data, ensure_ascii=False).encode()
        self.headers_for(status, "application/json; charset=utf-8", len(body))
        self.end_headers()
        self.wfile.write(body)

    def file_response(self, file, mime, download=False, head=False, ranged=False):
        with file.open("rb") as source:
            size = file.stat().st_size
            start, finish = 0, size - 1
            requested = self.headers.get("Range") if ranged else None
            if requested:
                span = re.fullmatch(r"bytes=(\d*)-(\d*)", requested)
                if span and (span[1] or span[2]):
                    start = int(span[1]) if span[1] else max(0, size - int(span[2]))
                    if span[1] and span[2]:
                        finish = min(finish, int(span[2]))
                if not span or not (span[1] or span[2]) or start > finish:
                    self.headers_for(416, "text/plain", 0)
                    self.send_header("Content-Range", f"bytes */{size}")
                    self.end_headers()
                    return
            length = finish - start + 1
            self.headers_for(206 if requested else 200, mime, length,
                             policy="default-src 'none'; sandbox" if mime == "image/svg+xml" else POLICY)
            if ranged:
                self.send_header("Accept-Ranges", "bytes")
            if requested:
                self.send_header("Content-Range", f"bytes {start}-{finish}/{size}")
            if download:
                self.send_header("Content-Disposition", "attachment; filename*=UTF-8''" + quote(file.name))
            self.end_headers()
            if head:
                return
            source.seek(start)
            try:
                while length:
                    chunk = source.read(min(256 * 1024, length))
                    if not chunk:
                        break
                    self.wfile.write(chunk)
                    length -= len(chunk)
            except (BrokenPipeError, ConnectionResetError, ConnectionAbortedError):
                pass

    def catalog_response(self):
        self.json_response({"assets": list(self.server.assets.values()), "issues": self.server.issues,
                            "groups": GROUPS, "repository": REPOSITORY, "token": self.server.token})

    def get(self, head=False):
        if not self.allowed_host():
            self.send_error(403)
            return
        request = urlsplit(self.path)
        path = request.path
        if path in STATIC:
            name, mime = STATIC[path]
            self.file_response(HERE / name, mime + "; charset=utf-8", head=head)
            return
        if path == "/api/catalog" and not head:
            self.catalog_response()
            return
        job = re.fullmatch(r"/api/upload/([0-9a-f]{32})", path)
        if job and not head:
            status = self.server.jobs.get(job[1])
            self.json_response(status or {"message": "找不到这批上传记录。"}, 200 if status else 404)
            return
        media = re.fullmatch(r"/(media|download|poster)/([0-9a-f]{24})", path)
        if media:
            asset, file = self.server.lookup(media[2])
            if file:
                if media[1] == "poster":
                    poster = self.server.make_poster(asset, file)
                    if poster:
                        self.file_response(poster, "image/jpeg", head=head)
                        return
                else:
                    self.file_response(file, media_type(file, asset["preview"]),
                                       media[1] == "download" or asset["preview"] == "source",
                                       head=head, ranged=True)
                    return
        self.send_error(404)

    def do_GET(self):
        self.get()

    def do_HEAD(self):
        self.get(head=True)

    def do_POST(self):
        if (not self.allowed_host() or self.headers.get("Origin") != self.server.origin
                or not secrets.compare_digest(self.headers.get("X-Workbench-Token", ""), self.server.token)):
            self.send_error(403)
            return
        try:
            length = int(self.headers.get("Content-Length", "0"))
            if length < 2 or length > 100_000 or self.headers.get_content_type() != "application/json":
                raise ValueError("请求格式无效。")
            body = json.loads(self.rfile.read(length))
            if self.path == "/api/refresh":
                assets, issues = scan(PROJECT)
                with self.server.lock:
                    self.server.assets, self.server.issues = assets, issues
                self.catalog_response()
            elif self.path == "/api/upload" and isinstance(body, dict):
                self.json_response({"job": self.server.start_upload(body.get("ids"))}, 202)
            else:
                self.send_error(404)
        except (ValueError, UnicodeError) as exc:
            self.json_response({"message": str(exc)}, 400)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--port", type=int, default=8767)
    parser.add_argument("--open", action="store_true")
    args = parser.parse_args()
    with tempfile.TemporaryDirectory(prefix="wanxi-posters-") as posters:
        try:
            app = Workbench(args.port, Path(posters))
        except OSError:
            if args.port == 0:
                raise
            app = Workbench(0, Path(posters))
        with app:
            print(f"晚熙素材工作台  {app.origin}", flush=True)
            if args.open:
                threading.Thread(target=functools.partial(webbrowser.open, app.origin), daemon=True).start()
            try:
                app.serve_forever()
            except KeyboardInterrupt:
                pass


if __name__ == "__main__":
    main()
