# Windows 安装包构建与验收

在 Windows x64 使用 Python 3.11 或 3.12、PowerShell、系统自带的 `curl.exe` 和 `tar.exe`，以及 .NET Framework 4.x 的 x64 C# 编译器。请使用较短的本地工作路径，为临时文件预留约 5 GB 空间。

在仓库根目录执行：

```powershell
python -m pip download --only-binary=:all: --no-deps beautifulsoup4==4.13.5 soupsieve==2.8 -d build/wheels
python installer/build.py
```

- `build.py` 从 [v5.0.0 发行包](https://github.com/shanpi990/Ai-Plan-preparation/releases/tag/v5.0.0) 提取运行库及脱敏数据，用当前仓库中的同名代码文件构建客户端，重新编译启动器。新增程序模块时需同步更新 `stage()` 的文件范围。
- 编译前检查发行包、NSIS 和两个 wheel 的 SHA-256，以及 WebView2 离线安装程序的微软签名。微软安装程序使用 Evergreen 下载链接，版本可能变化。构建缓存位于 `build/`，需要刷新时移走 `build/WebView2.exe`。
- 安装范围仅为当前用户。安装包将 VC++ DLL 放在使用它们的程序目录中。WebView2 检测和静默安装依据[微软的部署说明](https://learn.microsoft.com/microsoft-edge/webview2/concepts/distribution)。
- `dist/` 中的 `-Setup.exe` 和 `.exe.sha256` 是发布附件。请勿提交 `build/`、`dist/` 或本机运行数据。

## 验收

在独立的 Windows 测试账户中安装，再执行：

```powershell
python installer/smoke.py "$env:LOCALAPPDATA\AIPlanReview"
```

脚本依次校验文件清单、识别 OCR 自检样图、将样例 Word 转换成 PDF 和 PNG，最后启动隐藏的 WebView2 窗口，检查默认记录是否显示 216 条意见。无需配置模型。

发布前另行检查下列场景。

1. 在未装 WebView2 的干净系统上断网安装，检查窗口是否能打开。
2. 用开始菜单的「校验程序文件」检查一次。关闭客户端，在测试目录中移走一个 JS 文件，确认能报出文件名。再次运行安装包，确认文件恢复、已有配置与记录不变。
3. 用深基坑样例导出批注版，用 SMW 首审样例导出修订版，再导入复审记录核对两轮结果。
4. 退出并卸载，检查快捷方式和程序文件已移除，用户的配置、资料、成果和记录仍在。

## 在线安装版 v5.1.0

同样准备前文的两个 wheel，再运行以下命令。构建机需安装 Python 包 `cryptography`。目标电脑使用 Windows 自带的 .NET Framework 4.8。

```powershell
python -m pip install cryptography
python installer/online/pack.py
python installer/online/test.py
```

`pack.py` 复用 `build.py` 中的发行包校验、文件选择和启动器编译步骤，分出工作台、Python、演示资料、图纸 OCR、文档转换五个 ZIP 格式的 `.component` 文件。构建时校验微软 WebView2 引导程序的签名。发布时应把 `dist/online/` 中同一次构建的安装器、校验文件和五个组件一起放到对应版本的 GitHub Release，保持文件名不变。

- **组件清单**随安装器嵌入，包含每个归档和解包文件的 SHA-256。本次构建生成一次性 RSA 密钥，签名后仅嵌入公钥。该签名用于校验本版本清单与组件的一致性，不能代替 Windows 代码签名。更换版本要同时更新 `pack.py`、`Manager.cs` 的版本号、下载路径及文档。
- **下载与修复**由 `Manager.cs` 负责。先检查已安装文件，按缺失或损坏的组件发起下载。中断的数据留在安装目录下的 `.cache`，支持 HTTP Range。服务器返回完整响应时会从头写入。全部下载通过校验后，解包至临时目录并逐文件验证，再写入安装目录。已有资料和本机配置只补缺失文件。
- **组件管理**由 `Window.cs` 提供。重新运行相同版本的安装器可修复文件。版本固定，升级时需取得新版本安装器。在线版和离线版使用不同目录、快捷方式和卸载项。
- **自动化测试**使用 `Test.cs` 引用实际的安装器程序集。默认在临时目录中运行本地 HTTP 服务，验证下载中断、损坏拒绝、最小安装与修复、补装及移除、数据保留、WebView2 窗口、OCR 和文档转换。另可在无现存在线版的测试账户运行 `python installer/online/test.py --integration` 创建并移除测试快捷方式和卸载项。在发布后用 `python installer/online/test.py --public` 从实际发布地址下载默认组件并启动样例。
