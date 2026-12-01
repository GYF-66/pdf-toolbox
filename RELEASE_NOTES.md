# pdf工具包 v1.3.2

修复点击“打开生成的 PDF”提示“找不到应用程序”的问题：结果直接在软件内置编辑器中打开，无需设置系统默认 PDF 阅读器；左侧可查看和点击生成的书签。

**原版地址：https://github.com/wmjordan/PDFPatcher/releases/tag/v1.1**

本项目基于 WMJordan / PDFPatcher 二次开发，保留原作者署名、原授权及第三方说明；非原作者或 OpenAI / Codex 官方发布。

- 同一输出重复打开会切换到已有标签，不重复创建编辑器。
- 开始生成前先选择新 PDF 的保存位置和名称，批量任务先选文件夹；取消选择不启动任务，原文件与已有输出保留，批量重名自动编号。
- 任务区“打开输出”和 PDF 日志链接也直接使用内置编辑器。
- 输出被移动或删除时明确提示重新生成，并停用失效的打开按钮。
- 程序与启动器版本均为 1.3.2.0，继续按版本隔离实例，避免旧 1.3.0 窗口接管新版。
- 保留 1.3.1 的彩色扫描结构增强及“题型 → 章节 → 第 N 题”书签；原有 136 页扫描资料结果为 16 条题型/章节、335 个题目书签，另有 25 处题号标记未确认，可能有漏项。
- 文字、扫描、混合 PDF 使用同一入口，直接另存目录 PDF；原文件保留。扫描 OCR 仍需 Windows 10/11 及相应 OCR 语言组件。

下载 pdf-toolbox-v1.3.2-win-x86.exe 后运行，确认标题为 **pdf工具包 [1.3.2.0]**。也可下载完整便携 ZIP。使用方法见 SMART_DIRECTORY_README.md；相对原版的完整对比见 SECONDARY_DEVELOPMENT.md。保留红色 PDF 图标与现有工作区布局。

---

# pdf工具包 v1.3.1

本版修复扫描题库只有逐页导航的问题。选择 PDF，点击底部“智能生成目录”，即可直接保存带书签的新 PDF；文字、扫描及混合文档使用同一个入口，不需要导出 XML、合并或再次导入。

**原版地址：https://github.com/wmjordan/PDFPatcher/releases/tag/v1.1**

本项目基于 WMJordan / PDFPatcher 二次开发，保留原作者署名、原授权及第三方说明；非原作者或 OpenAI / Codex 官方发布。

## 本次修复

- 新旧版本按版本号分别启动；同版本再次打开 PDF 仍转交给当前窗口，避免新包被旧窗口接管。
- 增强浅色章节与白字彩色底框，清理题号边缘，补识别题型大标签，并把 OCR 倾斜坐标映射回原图。
- 按实际识别结果组织“题型 → 章节 → 第 N 题”书签；已识别题号直接写入新 PDF，未确认项提示检查，不凭连续数字补造题号。
- 只有“第 X 页”导航的旧文件会重新识别；有效已有目录保留。自动为新输出编号，保留原文件，支持取消及清理临时文件。
- 修复扫描任务关闭时的原生上下文释放顺序；任务中关闭窗口会先取消并等待清理。
- 保留 pdf工具包 名称、Codex 风格工作区和红色 PDF 图标，原有提取、合并、拆分等能力继续保留。

实测同一份 136 页扫描资料得到 16 条题型/章节、335 个题目书签；另有 25 处标记未确认题号，仍需核对漏项。旧 1.3.0 结果为 136 条逐页导航。本版不保证任意扫描件完整识别。

## 下载与使用

- pdf-toolbox-v1.3.1-win-x86.exe：单文件启动包。
- pdf-toolbox-v1.3.1-portable-win-x86.zip：完整便携目录，解压后运行 pdf工具包.exe。
- SHA256SUMS.txt：发布文件校验值。
- MODIFIED_FILE.zip / DIFF_FILE.patch：二开源码快照与相对用户提供的原版源码的补丁。

扫描识别需要 Windows 10/11 及对应 OCR 语言组件，在本机处理文件。主程序沿用 .NET Framework 4.x；旧识别文本工具仍保留 MODI 引擎。操作详见 SMART_DIRECTORY_README.md；完整原版对比见 SECONDARY_DEVELOPMENT.md。

---

# pdf工具包 v1.2.0

基于 WMJordan / PDFPatcher 的独立二次开发，采用 Codex 风格的桌面工作区并简化日常 PDF 处理流程。

**原版地址：https://github.com/wmjordan/PDFPatcher/releases/tag/v1.1**

原作者署名、原始授权协议与第三方说明均保留。本项目非原作者或 OpenAI / Codex 的官方发布。

## 相对原版的优化

| 原版使用方式 | 本版改进 |
| --- | --- |
| 菜单和多处工具入口 | 浅灰分组侧栏、工具搜索、收起导航与常用工具工作台 |
| 处理参数分散 | 九类工作流统一为“选择文件 → 常用设置 → 输出与执行”，高级参数折叠 |
| 执行日志覆盖功能区域 | 底部任务区，保留处理上下文，直接打开输出或文件夹 |
| 取消、异常等状态可能误显示完成 | 分别呈现成功、停止、失败与含错误结束，分离批量和当前进度 |
| 部分常用设置层级较深 | 页面图片格式和 DPI 前置，重命名保留模板预览 |
| 原有产品标识与旧视觉 | 更名 pdf工具包，黑白灰界面、线性工具图标及红底白色折角的多尺寸 PDF 产品图标 |
| 原版更新源 | 本二开仓库独立 GitHub Release 更新检查 |
| 源码构建 | 固定版本依赖、可复现测试、完整便携 ZIP 和单 EXE 启动包 |

继续保留编辑器、结构探查器、合并、拆分、页面与图片提取、页面渲染、自动书签、信息导入导出、批量修改与重命名等原有能力。详细对比：[SECONDARY_DEVELOPMENT.md](https://github.com/GYF-66/pdf-toolbox/blob/main/SECONDARY_DEVELOPMENT.md)。

## 下载

- **pdf-toolbox-v1.2.0-win-x86.exe**：单文件便携启动包，自动校验并展开完整运行文件后启动。
- **pdf-toolbox-v1.2.0-portable-win-x86.zip**：完整便携版，解压后运行 pdf工具包.exe。
- **SHA256SUMS.txt**：下载文件校验值。
- **MODIFIED_FILE.zip / DIFF_FILE.patch**：本次源码快照和相对所提供原版源码的可重建补丁。

Windows x86，主程序使用 .NET Framework 4.x。单文件包展开到当前用户 LocalAppData/pdf-toolbox/1.2.0 的独立目录，无需覆盖原版。

## 验证与说明

已运行固定三页 PDF 的提取、重排、拆分、合并、书签与信息导入导出、图像提取、指定页渲染、自动书签、复制式重命名和 JBIG2 编解码检查。UI 回归覆盖全部功能入口与异步任务状态；单 EXE 已真实启动，验证含中文及空格的 PDF 参数、版本标题及正常退出。

OCR 仍依赖 Microsoft Office MODI；测试环境未安装该组件，实际 OCR 识别未列入已通过项目。其他环境与任意真实文档尚未穷举。完整范围：[TEST_REPORT.md](https://github.com/GYF-66/pdf-toolbox/blob/main/TEST_REPORT.md)。

界面方法参考 unslop by Damir Sokolovsky，CC BY 4.0。来源和组件说明见 THIRD_PARTY_NOTICES.md。
