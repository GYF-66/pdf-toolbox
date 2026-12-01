# pdf工具包

## 1.3.2：生成后直接在软件中查看 PDF

选择 PDF → 点击底部“智能生成目录” → 选择新文件保存位置 → 确认后生成 → 在软件内打开结果。批量处理先选择输出文件夹，取消选择就不启动任务，原文件和已有输出均保留。文字版、扫描版和混合版自动分流，省去手动 XML 导出、导入和合并。扫描页使用 Windows 本地 OCR，并增强浅色标题、彩色底框及题号，按实际识别结果生成“题型 → 章节 → 第 N 题”书签。没有可靠章节时会明确提示，并提供逐页导航。

详见 [一键使用说明](SMART_DIRECTORY_README.md)。

基于 **WMJordan / PDFPatcher** 的 Windows PDF 桌面工具二次开发。采用 Codex 风格的侧栏和工作区，重新梳理日常处理流程，保留原有 PDF 处理能力。

**原版地址：https://github.com/wmjordan/PDFPatcher/releases/tag/v1.1**

这是独立二开版本，非原作者或 OpenAI / Codex 的官方发布。原作者署名、原始授权协议和第三方说明均保留。

![pdf工具包工作台](docs/screenshots/workspace.png)

## 下载与运行

从 [Releases](https://github.com/GYF-66/pdf-toolbox/releases) 下载：

- pdf-toolbox-v1.3.2-win-x86.exe：单文件便携启动包，校验并展开完整运行文件后启动。
- pdf-toolbox-v1.3.2-portable-win-x86.zip：完整便携运行目录，解压后打开“pdf工具包.exe”。

主程序沿用 .NET Framework 4.0，运行于 Windows 的 .NET Framework 4.x 环境。ZIP 中的 DLL 与 EXE 要放在一起。“智能生成目录”的扫描页识别使用 Windows 10/11 本地 OCR，需要已安装的相应语言组件；旧“识别文本”工具仍使用 Microsoft Office MODI。

## 本版改进

- “打开生成的 PDF”直接进入内置文档编辑器，不再依赖系统默认 PDF 阅读器；重复打开切换到已有标签，文件已被移动或删除时明确提示。
- 开始生成前先选择保存位置；单个文件可自定义位置和名称，批量选择文件夹并自动避开重名。取消选择不启动任务。任务区打开 PDF 与日志 PDF 链接也使用内置编辑器。

- 新旧版本按版本号分别启动；同版本再次打开 PDF 仍转交给当前窗口，避免新包被旧窗口接管。
- 智能生成目录统一文字、扫描及混合 PDF 的处理入口，直接保存带书签的新 PDF。
- 彩色扫描题库采用原页与增强图双通道 OCR，校正倾斜坐标，补识别大标签和题号；旧版生成的逐页导航会重新分析。
- 题号只采用实际 OCR 结果，跳过未确认项并提示检查，不按连续数字补造题号。
- 无可靠章节标题时明确提示并生成逐页导航；重名输出自动编号，保留原文件。
- 工具搜索、分组侧栏、可收起导航和最近文件工作台。
- 九类处理页面统一为选择文件、常用设置、输出与执行；高级设置折叠。
- 任务日志放在底部，保留处理上下文；提供打开输出和文件夹入口。
- 修正取消、异常和日志错误的完成状态判断，分开更新批量进度。
- 页面转图片的格式和 DPI 提升为常用设置，重命名先预览模板。
- 统一黑白灰工作区与线性图标，产品标识采用红底白色折角 PDF 图标，提供多分辨率 ICO。
- 二开仓库独立更新地址、固定依赖构建与单 EXE 启动包。

详细原版对比见 [二次开发说明](SECONDARY_DEVELOPMENT.md)，操作步骤见 [使用说明](QUICK_START.md)，验证范围见 [测试报告](TEST_REPORT.md)。

日常目录生成见 [一键使用说明](SMART_DIRECTORY_README.md)。高级 XML 操作仍可参考 [书签使用 README](BOOKMARK_README.md)。

## 构建

在 Windows PowerShell 中运行 build/build.ps1。脚本恢复固定版本依赖，以 x86 Release 构建；使用 .NET Framework 4.7.2 或更新的运行时运行构建编译器。生成 bin/Release/PDFPatcher.exe。使用 Python 3 运行 build/package.py 可生成便携 ZIP 和单文件启动包。

运行 python build/verify.py 可复现固定 PDF 的界面与功能检查。图标源脚本为 build/create_icon.py，重新生成图标时另需 Pillow。

运行 python build/verify-smart.py --input "需要测试的.pdf" 可验证一键目录输出、书签及原始页面内容保留。扫描 PDF 会实际调用本机 Windows OCR，长文档耗时较长。可用 --binary-dir 指定解压后的运行目录，详见 [测试报告](TEST_REPORT.md)。

完整原版说明见 [UPSTREAM_README.md](UPSTREAM_README.md)。界面方法参考 **unslop by Damir Sokolovsky，CC BY 4.0**；来源与运行库说明见 [THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md)。原授权文本见 [授权协议.txt](授权协议.txt)。
