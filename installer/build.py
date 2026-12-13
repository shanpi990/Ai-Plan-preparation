"""在 Windows x64 上运行 python installer/build.py。只取已校验的发行包和明确列出的源码。"""
from pathlib import Path
import hashlib
import os
import shutil
import subprocess
import tempfile
import zipfile

ROOT = Path(__file__).resolve().parents[1]
BUILD = ROOT / "build"
BUILD.mkdir(exist_ok=True)
DIST = ROOT / "dist"
DIST.mkdir(exist_ok=True)
VERSION = "5.0.1"
APP = "程序文件"
RUNTIMES = ("运行库/", "客户端运行库_v1/", "读图引擎/运行库/", "native/")
BASE = "https://github.com/shanpi990/Ai-Plan-preparation/releases/download/v5.0.0/AI-Plan-Review-v5.0.0-Windows-x64.zip"
NSIS = "https://github.com/electron-userland/electron-builder-binaries/releases/download/nsis-3.0.4.1/nsis-3.0.4.1.7z"
WEBVIEW = "https://go.microsoft.com/fwlink/?linkid=2124701"
WHEELS = {
    "beautifulsoup4-4.13.5-py3-none-any.whl": "642085eaa22233aceadff9c69651bc51e8bf3f874fb6d7104ece2beb24b47c4a",
    "soupsieve-2.8-py3-none-any.whl": "0cc76456a30e20f5d7f2e14a98a4ae2ee4e5abdc7c5ea0aafe795f344bc7984c",
}


def sha(path):
    with path.open("rb") as f:
        return hashlib.file_digest(f, "sha256").hexdigest()


def fetch(name, url, digest=None):
    path = BUILD / name
    if not path.exists():
        part = path.with_suffix(".partial")
        subprocess.run(["curl.exe", "-fLsS", "--retry", "3", "-o", part, url], check=True)
        part.replace(path)
    if digest and sha(path) != digest:
        raise ValueError(f"SHA-256 校验失败，请清理后重新下载 {path}")
    return path


def stage(root, archive):
    app = root / APP
    with zipfile.ZipFile(archive) as z:
        for name in z.namelist():
            if name.startswith(APP + "/"):
                if name.split("/", 1)[1].startswith(RUNTIMES):
                    z.extract(name, root)
                elif not name.endswith("/"):
                    # 仅覆盖发行包中已有的应用文件，不收集本机运行数据。
                    (root / name).parent.mkdir(parents=True, exist_ok=True)
                    shutil.copyfile(ROOT / name, root / name)
            elif name.startswith(("参考文件/", "审查记录/", "审查结果/", "配置文件/")):
                z.extract(name, root)
    for name, digest in WHEELS.items():
        wheel = BUILD / "wheels" / name
        if not wheel.is_file() or sha(wheel) != digest:
            raise ValueError(f"缺少或校验失败：{wheel}，请按构建说明下载依赖")
        with zipfile.ZipFile(wheel) as z:
            z.extractall(app / "运行库/Lib/site-packages")

    # 在加载原生模块的进程旁放置同一套 VC++ DLL，不修改系统目录或 PATH。
    for folder in ("native/LibreOffice/program", "读图引擎/运行库"):
        for pattern in ("msvcp140*.dll", "vcruntime140*.dll", "concrt140.dll"):
            for dll in (app / "native/poppler/Library/bin").glob(pattern):
                shutil.copyfile(dll, app / folder / dll.name)

    csc = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    subprocess.run([csc, "/nologo", "/target:winexe", "/platform:x64", "/codepage:65001",
                    "/win32icon:" + str(app / "客户端图标_v1.ico"),
                    "/out:" + str(root / "施工方案AI审查.exe"), ROOT / APP / "便携启动器.cs"], check=True)
    files = sorted(p for p in app.rglob("*") if p.is_file())
    manifest = app / "manifest.sha256"
    manifest.write_text("".join(f"{sha(p)}  {p.relative_to(app)}\n" for p in files), encoding="utf-8")
    # 卸载只移除本安装程序写入的程序文件，保留用户新增文件及全部数据目录。
    def line(op, p):
        name = str(p.relative_to(root)).replace("$", "$$")
        return f'{op} "$INSTDIR\\{name}"\n'
    with (root / "remove.nsh").open("w", encoding="utf-8-sig") as f:
        for p in [*files, manifest]:
            f.write(line("Delete", p))
        for p in sorted((p for p in app.rglob("*") if p.is_dir()), reverse=True):
            f.write(line("RMDir", p))
        f.write(line("RMDir", app))
    print(f"已准备 {len(files)} 个程序文件", flush=True)


def main():
    archive = fetch("base.zip", BASE, "585fd085cc9625248c8784c5da19b33aa39650a08dc46ee1aa1a3fc2107bcdac")
    compiler = fetch("nsis.7z", NSIS, "9877df902530f96357d13a7a31ae2b9df67f48b11ffc9a1700a7c961574ec5fa")
    web = fetch("WebView2.exe", WEBVIEW)
    subprocess.run([shutil.which("pwsh.exe") or "powershell.exe", "-NoProfile", "-Command",
                    "$s=Get-AuthenticodeSignature -LiteralPath '.\\WebView2.exe'; "
                    "if ($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notmatch 'CN=Microsoft Corporation,') { exit 1 }"],
                   cwd=BUILD, check=True)
    output = DIST / f"AI-Plan-Review-v{VERSION}-Windows-x64-Setup.exe"
    with tempfile.TemporaryDirectory(dir=BUILD) as tmp:
        root = Path(tmp)
        nsis = root / "nsis"
        nsis.mkdir()
        subprocess.run(["tar.exe", "-xf", compiler, "-C", nsis], check=True)
        stage(root, archive)
        subprocess.run([nsis / "Bin/makensis.exe", "/V2", "/INPUTCHARSET", "UTF8",
                        f"/DPAYLOAD={root}", f"/DOUTPUT={output}", f"/DWEB={web}",
                        f"/DVERSION={VERSION}", ROOT / "installer/setup.nsi"], check=True)
    checksum = sha(output)
    output.with_suffix(".exe.sha256").write_text(f"{checksum}  {output.name}\n", encoding="ascii")
    print(output, checksum)


if __name__ == "__main__":
    main()
