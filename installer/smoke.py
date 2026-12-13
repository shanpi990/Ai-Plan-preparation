"""仅在独立的安装测试目录内执行。运行实际 OCR、文档转换和隐藏的 WebView2 窗口。"""
from pathlib import Path
import json
import subprocess
import sys
import tempfile

root = Path(sys.argv[1]).resolve()
app = root / "程序文件"


def run(exe, *args):
    result = subprocess.run([exe, *args], cwd=root, check=True, capture_output=True,
                            encoding="utf-8", errors="replace", timeout=180)
    return result.stdout


run(root / "施工方案AI审查.exe", "--verify-silent")
print("安装清单校验通过")
with tempfile.TemporaryDirectory(dir=root / "运行数据") as tmp:
    folder = Path(tmp)
    if '--core' not in sys.argv:
        ocr = app / "读图引擎"
        event = json.loads(run(ocr / "运行库/python.exe", "-B", "-X", "utf8",
                           ocr / "读图引擎.py", "selftest").splitlines()[-1])
        assert event["event"] == "done", event
        print("OCR", event["text"])
        doc = root / "参考文件/SMW工法桩方案脱敏节选_v1.docx"
        run(app / "native/LibreOffice/program/soffice.exe",
            "-env:UserInstallation=" + (folder / "profile").as_uri(),
            "--headless", "--convert-to", "pdf", "--outdir", folder, doc)
        pdf = folder / doc.with_suffix(".pdf").name
        run(app / "native/poppler/Library/bin/pdftoppm.exe", "-singlefile", "-png", "-r", "72",
            pdf, folder / "preview")
        assert (folder / "preview.png").read_bytes().startswith(b"\x89PNG")
        print("DOCX → PDF → PNG 转换通过")

    # 沿用桌面入口的全部初始化逻辑，仅隐藏窗口、读取页面结果并自动关闭。
    test = r'''
import sys, runpy, time, traceback
from pathlib import Path
sys.path.insert(0, str(Path("程序文件/客户端运行库_v1").resolve()))
out = Path(sys.argv[1])
try:
    import webview, bs4, docx, pypdf, PIL, lxml.etree
    original = webview.create_window
    def create(*args, **kwargs):
        kwargs["hidden"] = True
        w = original(*args, **kwargs)
        def check():
            try:
                for _ in range(60):
                    value = w.evaluate_js("document.querySelector('#countAll')?.textContent")
                    if value == "216":
                        out.write_text(value, encoding="utf-8")
                        break
                    time.sleep(.25)
            finally:
                kwargs["js_api"]._allow = True
                w.destroy()
        w.events.loaded += check
        return w
    webview.create_window = create
    runpy.run_path("程序文件/桌面客户端_v4.py")["main"]()
except Exception:
    out.write_text(traceback.format_exc(), encoding="utf-8")
    raise
'''
    report = folder / "window.txt"
    try:
        run(app / "运行库/pythonw.exe", "-B", "-X", "utf8", "-c", test, report)
        assert report.read_text(encoding="utf-8") == "216"
    finally:
        if report.exists():
            print("桌面窗口", report.read_text(encoding="utf-8"))
