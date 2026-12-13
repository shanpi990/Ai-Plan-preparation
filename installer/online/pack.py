"""Build release-pinned component bundles and the online installer on Windows."""
from pathlib import Path
import gzip
import os
import shutil
import subprocess
import sys
import tempfile
import zipfile
from cryptography.hazmat.primitives import hashes
from cryptography.hazmat.primitives.asymmetric import rsa, padding

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent))
from build import BUILD, DIST, ROOT, BASE, fetch, sha, stage

VERSION = "5.1.0"
OUT = DIST / "online"
OUT.mkdir(exist_ok=True)
CSC = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
EDGE = "https://go.microsoft.com/fwlink/p/?LinkId=2124703"
BASE_HASH = "585fd085cc9625248c8784c5da19b33aa39650a08dc46ee1aa1a3fc2107bcdac"


def component(path):
    if path.startswith(("参考文件/", "审查记录/", "审查结果/")):
        return "samples"
    if path.startswith("程序文件/native/"):
        return "pages"
    if path.startswith("程序文件/读图引擎/运行库/"):
        return "ocr"
    if path.startswith(("程序文件/运行库/", "程序文件/客户端运行库_v1/")):
        return "python"
    return "app"


def bundle(root):
    groups = {key: [] for key in ("app", "python", "samples", "ocr", "pages")}
    for file in sorted(root.rglob("*")):
        name = file.relative_to(root).as_posix()
        if file.is_file() and name not in ("remove.nsh", "程序文件/manifest.sha256"):
            groups[component(name)].append(name)
    lines = []
    for key, names in groups.items():
        target = OUT / f"{key}-v{VERSION}.component"
        with zipfile.ZipFile(target, "w") as z:
            for name in names:
                info = zipfile.ZipInfo(name)
                info.compress_type = zipfile.ZIP_DEFLATED
                with (root / name).open("rb") as source, z.open(info, "w") as dest:
                    shutil.copyfileobj(source, dest, length=1024*1024)
                lines.append(f"F\t{key}\t{sha(root / name)}\t{name}")
        lines.append(f"P\t{key}\t{sha(target)}\t{target.stat().st_size}")
        print(target.name, len(names), target.stat().st_size, flush=True)
    # Pin the verification key in this particular bootstrapper. No private key is shipped.
    data = gzip.compress(("\n".join(lines) + "\n").encode(), mtime=0)
    key = rsa.generate_private_key(public_exponent=65537, key_size=3072)
    pub = key.public_key().public_numbers()
    (BUILD / "catalog.gz").write_bytes(data)
    (BUILD / "catalog.sig").write_bytes(key.sign(data, padding.PKCS1v15(), hashes.SHA256()))
    (BUILD / "catalog.key").write_bytes(pub.n.to_bytes(384, "big"))


def compile_setup():
    web = fetch("EdgeSetup.exe", EDGE)
    subprocess.run([shutil.which("pwsh.exe") or "powershell.exe", "-NoProfile", "-Command",
                    "$s=Get-AuthenticodeSignature -LiteralPath '.\\EdgeSetup.exe'; "
                    "if ($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notmatch 'CN=Microsoft Corporation,') { exit 1 }"],
                   cwd=BUILD, check=True)
    exe = OUT / f"AI-Plan-Review-v{VERSION}-Windows-x64-Online.exe"
    subprocess.run([CSC, "/nologo", "/codepage:65001", "/target:winexe", "/platform:x64",
                    "/optimize+", "/out:" + str(exe), "/win32icon:" + str(ROOT / "程序文件/客户端图标_v1.ico"),
                    "/r:System.IO.Compression.dll", "/r:System.IO.Compression.FileSystem.dll",
                    "/resource:" + str(web) + ",edge",
                    *[f"/resource:{BUILD / n},{n}" for n in ("catalog.gz", "catalog.sig", "catalog.key")],
                    HERE / "Manager.cs", HERE / "Window.cs"], check=True)
    exe.with_suffix(".exe.sha256").write_text(f"{sha(exe)}  {exe.name}\n", encoding="ascii")
    print(exe, exe.stat().st_size, sha(exe))


if __name__ == "__main__":
    if "--compile-only" not in sys.argv:
        with tempfile.TemporaryDirectory(dir=BUILD) as work:
            root = Path(work)
            stage(root, fetch("base.zip", BASE, BASE_HASH))
            bundle(root)
    compile_setup()
