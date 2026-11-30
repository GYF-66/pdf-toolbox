# pdf工具包 1.2.0 验证范围

测试输入为仓库 build/tests/input.pdf：三页 A4 PDF，每页含文字和图像，带标题、作者信息与两个书签。原版基线、改版和回滚版使用同一文件。

## 已执行的检查

- Windows x86 Release 构建通过；独立 build/build.ps1 构建通过。
- 功能页打开、九类工作流的主操作与输入文件传递通过。
- 提取第 1、3 页，检查页数、内容顺序、元数据和书签；重排为 3、1 页通过。
- 按每份两页拆分，检查 2+1 页；合并为五页通过。
- 信息与书签导出、导入后处理 PDF，检查书签保留通过。
- 三页内嵌图像的尺寸和像素内容检查通过。
- 只渲染第 2 页为 PNG，检查 A4 输出尺寸通过。
- 按标题生成书签、复制式重命名保留原始文件、JBIG2 编码和解码通过。
- 成功、停止、失败、含错误结束，以及实际 BackgroundWorker 异常、取消和日志错误状态通过。
- 工具搜索、侧栏展开与收起、1280×860 和 1024×720 页面检查通过。
- GitHub Release JSON 更新信息解析通过。
- 单 EXE 解压的 26 个文件与便携 ZIP 对照一致，运行文件 SHA256 校验通过。
- 真正启动单文件包后，观察到 pdf工具包 [1.2.0.0] 窗口；含中文和空格的 PDF 路径成功打开，主程序正常关闭，启动器与主程序退出状态均为 0。
- 对解压后的 pdf工具包.exe 再运行全部 UI 与功能回归，通过。

## 复现

在 Windows 上运行：

~~~powershell
powershell -ExecutionPolicy Bypass -File build/build.ps1 -Configuration Release
python build/verify.py
python build/package.py
~~~

verify.py 使用正式 Windows Forms 消息循环运行 UI 测试，结果、命令、stdout、stderr 和退出状态写入 test-results 的独立目录。可以用 --binary-dir 指定从启动包解压的完整运行目录；每次 --output 指向新的结果目录。测试工具在运行目录临时生成 UiSmoke.exe 和 FunctionalSmoke.exe，它们不进入发布包。

## 限制与已知警告

本机未安装 Microsoft Office MODI，实际 OCR 识别未测试。任意真实 PDF、所有加密类型、字体、系统版本与 DPI 组合未穷举。

继承的构建警告包括 ExtensionAttribute 重复定义、UndoManager.OnUndo 未赋值，以及旧 MSBuild 的 ToolsVersion 提示。本版未将这些警告声明为已消除。

早期 UI 测试直接调用 DoEvents，异步回调顺序与正式程序不一致；改用 Application.Run 后重新执行通过。早期失败记录在完整交付验证台账中保留。
