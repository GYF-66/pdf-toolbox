# pdf工具包

基于 **WMJordan / PDFPatcher** 的 Windows PDF 桌面工具二次开发。采用 Codex 风格的侧栏和工作区，重新梳理日常处理流程，保留原有 PDF 处理能力。

**原版地址：https://github.com/wmjordan/PDFPatcher/releases/tag/v1.1**

这是独立二开版本，非原作者或 OpenAI / Codex 的官方发布。原作者署名、原始授权协议和第三方说明均保留。

![pdf工具包工作台](docs/screenshots/workspace.png)

## 下载与运行

从 [Releases](https://github.com/GYF-66/pdf-toolbox/releases) 下载：

- pdf-toolbox-v1.2.0-win-x86.exe：单文件便携启动包，校验并展开完整运行文件后启动。
- pdf-toolbox-v1.2.0-portable-win-x86.zip：完整便携运行目录，解压后打开“pdf工具包.exe”。

主程序沿用 .NET Framework 4.0，运行于 Windows 的 .NET Framework 4.x 环境。ZIP 中的 DLL 与 EXE 要放在一起。OCR 仍需额外安装 Microsoft Office MODI；本版不内置 OCR 引擎。

## 本版改进

- 工具搜索、分组侧栏、可收起导航和最近文件工作台。
- 九类处理页面统一为选择文件、常用设置、输出与执行；高级设置折叠。
- 任务日志放在底部，保留处理上下文；提供打开输出和文件夹入口。
- 修正取消、异常和日志错误的完成状态判断，分开更新批量进度。
- 页面转图片的格式和 DPI 提升为常用设置，重命名先预览模板。
- 统一黑白灰工作区与线性图标，产品标识采用红底白色折角 PDF 图标，提供多分辨率 ICO。
- 二开仓库独立更新地址、固定依赖构建与单 EXE 启动包。

详细原版对比见 [二次开发说明](SECONDARY_DEVELOPMENT.md)，操作步骤见 [使用说明](QUICK_START.md)，验证范围见 [测试报告](TEST_REPORT.md)。

## 构建

在 Windows PowerShell 中运行 build/build.ps1。脚本恢复固定版本依赖，以 x86 Release 构建；使用 .NET Framework 4.7.2 或更新的运行时运行构建编译器。生成 bin/Release/PDFPatcher.exe。使用 Python 3 运行 build/package.py 可生成便携 ZIP 和单文件启动包。

运行 python build/verify.py 可复现固定 PDF 的界面与功能检查。图标源脚本为 build/create_icon.py，重新生成图标时另需 Pillow。

完整原版说明见 [UPSTREAM_README.md](UPSTREAM_README.md)。界面方法参考 **unslop by Damir Sokolovsky，CC BY 4.0**；来源与运行库说明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。原授权文本见 [授权协议.txt](授权协议.txt)。
