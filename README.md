# 施工方案 AI 审查客户端

把审查意见放回施工方案原文中核对。选中一条问题，可以同时看到**问题描述、修改建议和引用段落**。想让编制人先看意见，可以导出 Word 批注版。需要直接改稿时，在整改对照表里逐项编辑、勾选，再导出带修订痕迹或直接替换的 Word。

**[下载在线安装版 v5.1.0](https://github.com/shanpi990/Ai-Plan-preparation/releases/download/v5.1.0/AI-Plan-Review-v5.1.0-Windows-x64-Online.exe)** · [离线安装版](https://github.com/shanpi990/Ai-Plan-preparation/releases/tag/v5.0.1) · [便携版](https://github.com/shanpi990/Ai-Plan-preparation/releases/tag/v5.0.0) · [从源码运行](#从源码运行) · [项目结构](#项目结构)

![AI 诊断的三栏视图。左侧筛选问题，中间查看建议及原文依据，右侧核对引用上下文](docs/images/review.png)

*深基坑脱敏样例。选中 Q126 后，点击「查看上下文」可以检查被引用的句子和相邻段落。复核人可选择「需修改」「不采纳」或「需复核」，再保存复核记录。*

## Windows x64 下载与安装

| 版本 | 下载文件 | 适用场景 |
| --- | --- | --- |
| **[在线安装版 v5.1.0](https://github.com/shanpi990/Ai-Plan-preparation/releases/download/v5.1.0/AI-Plan-Review-v5.1.0-Windows-x64-Online.exe)** | `-Online.exe` · 2.38 MiB | 推荐。可访问 GitHub 时按需下载，之后可补装和修复组件。 |
| [离线安装版 v5.0.1](https://github.com/shanpi990/Ai-Plan-preparation/releases/download/v5.0.1/AI-Plan-Review-v5.0.1-Windows-x64-Setup.exe) | `-Setup.exe` · 701 MiB | 内网或网络不稳定。一次下载完整环境，含 WebView2 离线安装程序。 |
| [便携版 v5.0.0](https://github.com/shanpi990/Ai-Plan-preparation/releases/download/v5.0.0/AI-Plan-Review-v5.0.0-Windows-x64.zip) | `Windows-x64.zip` · 428 MiB | 保留旧版。完整解压到可写目录，再运行根目录的 EXE。电脑需已有 WebView2。 |

安装版支持 Windows 10 / 11 x64。GitHub 的 **Download ZIP** 和 **Source code** 是源码包。在线版只需下载 `-Online.exe`，无需手动下载或解压 `.component` 文件。两个安装器都未做代码签名，可用 PowerShell 的 `Get-FileHash` 对照[在线版](https://github.com/shanpi990/Ai-Plan-preparation/releases/tag/v5.1.0)或[离线版](https://github.com/shanpi990/Ai-Plan-preparation/releases/tag/v5.0.1)的 SHA-256。

### 在线版需要下载多少？

安装器本身约 2.38 MiB。**只做 Word 审查、批注和整改，保留默认选项即可**，另需下载约 26.2 MiB。已安装的组件会先在本机校验。若缺少 WebView2，会单独从微软下载运行时，流量另计。

![在线安装器显示必选环境、可选组件、WebView2 检测和预计下载大小](docs/images/online.png)

| 组件 | 首次下载 | 何时需要 |
| --- | ---: | --- |
| 审查工作台与 Python 运行环境 | 25.3 MiB | 必选。包含 Word 批注和修订导出，无需预装 Python 或 Office。 |
| 演示资料 | 0.9 MiB | 默认勾选。可离线体验下文的三个样例。 |
| 图纸 OCR | 106.4 MiB | 需要识别 PDF 图纸中的扫描文字时勾选。 |
| 文档转换 | 294.0 MiB | 需要将 Word 或 PDF 渲染为整页图片时勾选。 |

在线版安装到 `%LOCALAPPDATA%\AIPlanReviewOnline`，离线版安装到 `%LOCALAPPDATA%\AIPlanReview`。两者各自保存资料。使用在线版时可从「AI诊断 → 更多操作 → 组件管理」或开始菜单打开管理器，**退出客户端后**再安装、修复或取消勾选 OCR 和文档转换组件。下载暂停后可重新运行同版本安装器继续。

### 首次使用

1. 安装完成后启动客户端。保留演示资料时默认打开深基坑样例，查看历史记录和导出 Word 无需 API 密钥。未安装演示资料时可直接导入自己的方案。
2. 在「AI诊断」向下滚动到问题列表，按类别或优先级筛选。选择「更多操作 → 导出审查意见批注版 Word」，在「审查结果」中打开生成的文档。

## 用三个样例走完一次审查

从客户端左下角「打开资料目录」进入数据目录。切换样例时，在「AI诊断 → 更多操作 → 导入检查结果」选择 `审查记录` 下的 JSON。程序按文件指纹关联 `参考文件` 中的 Word 原件，修改过的副本可能无法自动关联。

| 演示记录 | 可以验证的操作 |
| --- | --- |
| [深基坑审查](审查记录/深基坑216条审查演示_v1.json) | 在 216 条历史意见中定位原文和表格，导出[批注版](审查结果/深基坑审查意见批注版_v1.docx)。意见来自完整方案，随附原文是脱敏节选。 |
| [SMW 工法桩首审](审查记录/SMW工法桩首审与人工复核整改_v1.json) | 查看 21 条意见、人工复核状态和 24 处可替换内容。一条意见可涉及多个段落。 |
| [SMW 工法桩复审](审查记录/SMW工法桩整改后复审对照_v1.json) | 查看 20 条复审意见，核对两轮对应关系，区分仍未修改、改得不彻底和本轮新增的问题。 |

### 整改文本

导入 SMW 首审记录，打开「整改文本」。左侧勾选拟采纳的修改，中间是替换前原文，右侧显示差异和可编辑的改文。选择「修订版」保留修改痕迹，或选择「直接替换版」并取消「附加审查批注」得到清洁版。点击「导出采纳的修改」后检查导出校验结果。

![整改对照表显示问题位置、替换前原文、增删标记、改文编辑框与 Word 导出选项](docs/images/edits.png)

[查看修订及批注版](审查结果/SMW工法桩整改修订及批注版_v1.docx) · [查看清洁版](审查结果/SMW工法桩整改清洁版_v1.docx)

### 复审对照

导入 SMW 复审记录后，页面会显示已有的两轮对照。点击「管理关联」或单条问题中的「调整关联」可以人工核对匹配关系。对自己的项目，先打开已完成的本轮结果，再从「更多操作 → 复审对照」选择上轮记录。「本轮未再报」仍需结合原文确认是否已解决。

![复审对照汇总上轮问题的处理状态，在本轮问题卡片上标出关联结果](docs/images/compare.png)

[查看工作台全貌](docs/images/overview.png) · [查看成效看板](docs/images/impact.png)（看板中的工时为估算值）

## 审查自己的方案

1. **配置模型。** 在「模型设置」填写接口地址、模型名和自己的密钥。新审查和生成整改建议会将相关内容发送至所选接口，可能产生费用。使用项目资料前请确认授权并按需脱敏。
2. **导入资料。** 在「AI诊断」导入 DOCX、PDF 或 TXT，检查方案类别、章节和图片。需要原位批注或修订时优先使用原始 DOCX。图纸参数经人工确认后再用于比对，图片审查需配置视觉模型。
3. **选定依据。** 在「重点关注」调整检查项，在「规范库」导入并校对需要的规范正文。仓库提供目录、条号索引和来源链接，未附完整规范正文库。
4. **诊断和交付。** 点击「开始AI诊断」，完成后逐条核实原文、设计条件及适用条文。保存复核记录后，可导出批注、整改稿或供编制助手使用的项目参数 JSON。

模型输出是待复核的建议。涉及工程参数、施工措施和规范适用性的结论，应由项目专业人员确认。

## 项目结构

```text
Ai-Plan-preparation/
├─ 程序文件/
│  ├─ 便携启动器.cs             Windows 入口与安装文件校验
│  ├─ 桌面客户端_v4.py          WebView2 窗口、默认样例、本地服务生命周期
│  ├─ 复审对照服务_v25.py      当前 HTTP 入口与两轮审查对照
│  ├─ 施工方案AI审查_v17.html   页面骨架，配合同目录的 JS 和 CSS
│  ├─ AI诊断引擎_v11.py        审查请求、结果处理和模型配置
│  ├─ 文档结构解析_v6.py        提取段落、表格及章节
│  ├─ Word整改导出_v1.py       写入批注和采纳的改文
│  └─ 读图引擎/                PDF 分块、OCR 及图纸参数提取
├─ 配置文件/                    方案类别、术语、规范索引和本机设置
├─ 参考文件/                    用于关联历史记录的 Word 原件
├─ 审查记录/                    可重新导入的审查、复核及复审 JSON
├─ 审查结果/                    导出的 Word 和项目参数 JSON
├─ 运行数据/                    运行时创建，存放日志、缓存和转换中间文件
├─ docs/images/                 README 的实机截图
├─ installer/                   离线安装包构建、卸载规则和验证脚本
│  └─ online/                   在线安装器、组件拆分和下载测试
└─ requirements.txt             源码启动所需的 Python 依赖
```

**从哪里读代码？** 桌面入口启动本地 HTTP 服务，WebView2 打开同一套前端。服务按 `复审对照服务_v25 → 图纸参数服务_v23 → 编审联动服务_v22 → server_v21 → server_v20 → server_v19` 逐层复用功能。`server_v20.py` 负责组合主页面与扩展脚本，`复审对照服务_v25.py` 追加对照和参数导出功能。不同版本号的文件可能仍被入口加载，清理旧文件前请先检查引用。

## 缺文件、升级与卸载

| 遇到的情况 | 处理方法 |
| --- | --- |
| 下载后找不到 EXE，或只复制了旧版 EXE | 直接下载上方安装包。旧版便携 ZIP 中的 EXE 依赖同级的整个 `程序文件` 目录。 |
| 怀疑文件不完整、OCR 或转换失败 | 在线版打开「组件管理」，勾选所需组件，点击「安装 / 修复」。只会下载缺失或校验失败的组件包。离线版可从开始菜单「校验程序文件」，再运行原安装包修复。 |
| 窗口空白或启动失败 | 查看 `运行数据\客户端运行日志_v2.log`。若系统已有损坏的 WebView2，可从[微软下载页](https://developer.microsoft.com/microsoft-edge/webview2/)修复运行时。 |
| 从便携版或离线版迁移至在线版 | 保留旧目录并备份。把自己的原件复制到新目录的 `参考文件`，再导入旧的审查 JSON。自行保存旧成果。安装程序不会自动搜索或删除旧版目录。 |

重装会更新程序文件，数据目录中已有的同名文件会保留。卸载可从 Windows「已安装的应用」进行，配置、参考文件、记录、成果、运行数据和共享的 WebView2 会保留。转交电脑前请另行处理这些资料和保存的模型凭据。

## 从源码运行

在 Windows x64 上准备 Python 3.12 和 WebView2，在仓库根目录打开 PowerShell。

```powershell
py -3.12 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe -B -X utf8 ".\程序文件\桌面客户端_v4.py"
```

只调试网页时可以改用下列命令，浏览器打开 `http://127.0.0.1:8876`。端口占用时会顺延到 8895 以内的首个可用端口。网页入口需手动导入演示记录，按 Ctrl+C 停止服务。

```powershell
.\.venv\Scripts\python.exe -B -X utf8 ".\程序文件\复审对照服务_v25.py"
```

源码的额外组件可从安装目录复制。OCR 需要完整的 `程序文件\读图引擎\运行库`，Word 转 PDF 使用 `程序文件\native\LibreOffice`。PDF 转图片从 Python 可执行文件的上两级目录查找 `native\poppler\Library\bin\pdftoppm.exe`，上述虚拟环境对应 `.venv\native\poppler`。

[读图引擎命令和自检](程序文件/读图引擎/读图引擎接入说明_v1.md) · [构建并测试安装包](installer/README.md)
