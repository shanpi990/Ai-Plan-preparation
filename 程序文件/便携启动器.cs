using System;
using System.IO;
using System.Diagnostics;
using System.Windows.Forms;
using System.Reflection;
using System.Security.Cryptography;
[assembly:AssemblyTitle("施工方案 AI 审查")]
[assembly:AssemblyProduct("施工方案 AI 审查客户端")]
[assembly:AssemblyVersion("5.0.1.0")]

class Launcher {
    const string Title = "施工方案 AI 审查";
    static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    static readonly string App = Path.Combine(Root, "程序文件");

    static void Require(string path) {
        if (!File.Exists(Path.Combine(App, path)))
            throw new FileNotFoundException("缺少 程序文件\\" + path);
    }

    static void Verify() {
        Require("manifest.sha256");
        int count = 0;
        using (var sha = SHA256.Create()) {
            foreach (var line in File.ReadLines(Path.Combine(App, "manifest.sha256"))) {
                string path = line.Substring(66);
                Require(path);
                using (var file = File.OpenRead(Path.Combine(App, path))) {
                    string hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                    if (!hash.Equals(line.Substring(0, 64), StringComparison.OrdinalIgnoreCase))
                        throw new IOException("文件校验失败：" + path);
                }
                count++;
            }
        }
        if (count == 0) throw new IOException("程序文件清单为空。");
    }

    [STAThread] static int Main(string[] args) {
        bool silent = Array.IndexOf(args, "--verify-silent") >= 0;
        try {
            AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling", false);
            AppContext.SetSwitch("Switch.System.IO.BlockLongPaths", false);
            if (silent || Array.IndexOf(args, "--verify") >= 0) {
                Verify();
                if (!silent) MessageBox.Show("程序文件完整，校验通过。", Title);
                return 0;
            }
            Require(@"运行库\pythonw.exe");
            Require(@"运行库\python312.dll");
            Require(@"客户端运行库_v1\webview\__init__.py");
            Require("桌面客户端_v4.py");
            Require("复审对照服务_v25.py");
            var start = new ProcessStartInfo(Path.Combine(App, @"运行库\pythonw.exe"),
                "-B -X utf8 \"" + Path.Combine(App, "桌面客户端_v4.py") + "\"");
            start.WorkingDirectory = Root;
            start.UseShellExecute = false;
            start.CreateNoWindow = true;
            using (var process = Process.Start(start)) {
                process.WaitForExit();
                if (process.ExitCode != 0)
                    throw new Exception("客户端异常退出，请查看运行数据中的客户端运行日志。");
            }
            return 0;
        } catch (Exception ex) {
            if (!silent) MessageBox.Show(ex.Message + "\n请关闭客户端后重新运行安装包修复。", Title,
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
