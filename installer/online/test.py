"""Exercise the compiled production manager with an isolated loopback origin."""
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from contextlib import ExitStack
import os
import shutil
import subprocess
import sys
import tempfile
import threading

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
OUT = ROOT / "dist/online"
EXE = next(OUT.glob("*-Online.exe"))
files = {f.name: f for f in OUT.glob("*.component")}
requests = []


class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        name = self.path.split("/")[-1]
        if name not in files:
            self.send_error(404)
            return
        source = files[name]
        size = source.stat().st_size
        offset = int(self.headers.get("Range", "bytes=0-")[6:-1])
        requests.append((name, offset))
        self.send_response(206 if offset else 200)
        if offset:
            self.send_header("Content-Range", f"bytes {offset}-{size-1}/{size}")
        self.send_header("Content-Length", str(size-offset))
        self.end_headers()
        try:
            with source.open("rb") as f:
                f.seek(offset)
                if self.path.startswith("/bad/"):
                    self.wfile.write(b"?" * (size-offset))
                else:
                    shutil.copyfileobj(f, self.wfile, 131072)
        except ConnectionError:
            pass


def run():
    csc = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    with tempfile.TemporaryDirectory(dir=ROOT / "build") as tmp:
        base = Path(tmp)
        root = base / "模拟 安装"
        root.mkdir()
        shutil.copy2(EXE, base)
        runner = base / "Test.exe"
        subprocess.run([csc, "/nologo", "/platform:x64", "/codepage:65001", "/out:"+str(runner),
                        "/r:"+str(base/EXE.name), HERE/"Test.cs"], check=True)
        with ExitStack() as stack:
            srv = stack.enter_context(ThreadingHTTPServer(("127.0.0.1", 0), Handler))
            threading.Thread(target=srv.serve_forever, daemon=True).start()
            stack.callback(srv.shutdown)
            url = f"http://127.0.0.1:{srv.server_port}/"

            def test(mode):
                subprocess.run([runner, root, url, mode], timeout=600, check=True)

            test("window")
            shutil.copyfile(root/"preview.png", ROOT/"build/preview.png")
            if "--integration" in sys.argv:
                test("integration")
                return
            if "--window" in sys.argv:
                return
            if "--public" in sys.argv:
                url = "https://github.com/shanpi990/Ai-Plan-preparation/releases/download/v5.1.0/"
                test("public")
            else:
                test("core")
                assert any(n.startswith("python-") and offset>0 for n, offset in requests)
                assert not any(n.startswith(("ocr-", "pages-")) for n, _ in requests)
            smoke = [sys.executable, "-X", "utf8", HERE.parent/"smoke.py", root]
            subprocess.run([*smoke, "--core"], check=True)
            if "--public" in sys.argv:
                return
            test("full")
            subprocess.run(smoke, check=True)
            test("remove")



if __name__ == "__main__":
    run()
