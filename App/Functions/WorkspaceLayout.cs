using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PDFPatcher.Functions
{
	internal sealed class WorkflowSection : UserControl
	{
		readonly TableLayoutPanel _layout;
		readonly Button _toggle;
		internal readonly TableLayoutPanel Content;
		internal bool Expanded { get; private set; }
		internal WorkflowSection(string number, string title, string hint = null, bool collapsible = false) {
			AutoScaleMode = AutoScaleMode.None;
			AutoSize = true; AutoSizeMode = AutoSizeMode.GrowAndShrink;
			BackColor = WorkspaceTheme.Surface; Margin = new Padding(0, 0, 0, 16);
			Padding = new Padding(16);
			_layout = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty };
			_layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			Content = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Top, ColumnCount = 1, Margin = new Padding(0, 12, 0, 0) };
			Content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			if (collapsible) {
				_toggle = WorkspaceTheme.Button("＋  " + title, (s, e) => SetExpanded(!Expanded));
				_toggle.Tag = title; _toggle.TextAlign = ContentAlignment.MiddleLeft;
				_toggle.Dock = DockStyle.Top; _toggle.FlatAppearance.BorderSize = 0;
				_layout.Controls.Add(_toggle);
			}
			else {
				var label = new Label { Text = number + "   " + title, Font = WorkspaceTheme.Section, ForeColor = WorkspaceTheme.Ink, AutoSize = true, Margin = Padding.Empty };
				_layout.Controls.Add(label);
			}
			if (!String.IsNullOrEmpty(hint)) _layout.Controls.Add(new Label { Text = hint, AutoSize = true, Dock = DockStyle.Top, ForeColor = WorkspaceTheme.Muted, Font = WorkspaceTheme.Small, Margin = new Padding(0, 6, 0, 0) });
			_layout.Controls.Add(Content);
			Controls.Add(_layout);
			SetExpanded(!collapsible);
		}
		internal void Add(Control control, int height = 0) {
			if (control == null) return;
			control.Dock = DockStyle.Top; control.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
			control.Margin = new Padding(0, Content.Controls.Count == 0 ? 0 : 8, 0, 0);
			if (height > 0) { control.AutoSize = false; control.Height = height; }
			Content.Controls.Add(control, 0, Content.RowCount++);
			control.Visible = true;
		}
		internal void SetExpanded(bool expanded) {
			Expanded = expanded; Content.Visible = expanded;
			if (_toggle != null) { _toggle.Text = (expanded ? "－  " : "＋  ") + (string)_toggle.Tag; _toggle.AccessibleDescription = expanded ? "收起高级选项" : "展开高级选项"; }
		}
	}

	internal sealed class WorkflowPage : UserControl
	{
		readonly TableLayoutPanel _stack;
		readonly Panel _footer;
		internal WorkflowPage(string title, string description) {
			Name = "WorkflowPage"; AutoScaleMode = AutoScaleMode.None; Dock = DockStyle.Fill; BackColor = WorkspaceTheme.Background;
			var header = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = WorkspaceTheme.Background };
			header.Controls.Add(new Label { Text = title, Font = WorkspaceTheme.Heading, ForeColor = WorkspaceTheme.Ink, Location = new Point(24, 16), AutoSize = true });
			header.Controls.Add(new Label { Text = description, Font = WorkspaceTheme.Body, ForeColor = WorkspaceTheme.Secondary, Location = new Point(26, 60), AutoSize = true });
			var scroll = new Panel { Name = "WorkflowScroll", Dock = DockStyle.Fill, AutoScroll = true, BackColor = WorkspaceTheme.Background };
			_stack = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Padding = new Padding(24, 0, 24, 8) };
			_stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			scroll.Controls.Add(_stack);
			_footer = new Panel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(24, 12, 24, 12), BackColor = WorkspaceTheme.Surface };
			Controls.Add(scroll); Controls.Add(_footer); Controls.Add(header);
		}
		internal WorkflowSection Section(string number, string title, string hint = null, bool advanced = false) {
			var section = new WorkflowSection(number, title, hint, advanced) { Dock = DockStyle.Top };
			_stack.Controls.Add(section, 0, _stack.RowCount++); return section;
		}
		internal void Output(Control picker, params Control[] actions) {
			var table = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty };
			table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			table.Controls.Add(new Label { Text = "03   输出与执行", Font = WorkspaceTheme.Section, AutoSize = true, ForeColor = WorkspaceTheme.Ink, Margin = new Padding(0, 0, 0, 8) });
			if (picker != null) { picker.Dock = DockStyle.Top; picker.Margin = new Padding(0, 0, 0, 8); picker.Visible = true; table.Controls.Add(picker); }
			var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top, WrapContents = true, Margin = Padding.Empty };
			foreach (var action in actions.Where(a => a != null)) {
				action.Dock = DockStyle.None; action.Anchor = AnchorStyles.Top | AnchorStyles.Left; action.Visible = true;
				if (action is Button) { action.AutoSize = true; action.MinimumSize = new Size(120, 40); action.Padding = new Padding(16, 4, 16, 4); }
				action.Margin = new Padding(0, 0, 12, 0); buttons.Controls.Add(action);
			}
			table.Controls.Add(buttons); _footer.Controls.Add(table);
		}
	}

	internal static class WorkspaceLayout
	{
		internal static IEnumerable<Control> Descendants(Control parent) {
			foreach (Control c in parent.Controls) { yield return c; foreach (var child in Descendants(c)) yield return child; }
		}
		internal static Control Find(Control root, string name) => Descendants(root).FirstOrDefault(c => c.Name == name);

		internal static void NormalizePicker(Control picker) {
			if (picker == null || Find(picker, "WorkspacePicker") != null) return;
			var input = Descendants(picker).OfType<ComboBox>().FirstOrDefault();
			var browse = Descendants(picker).OfType<Button>().FirstOrDefault();
			var label = Descendants(picker).OfType<Label>().FirstOrDefault();
			if (input == null || browse == null || label == null) return;
			var table = new TableLayoutPanel { Name = "WorkspacePicker", Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = Padding.Empty };
			table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 144));
			table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
			label.Dock = DockStyle.Fill; label.AutoSize = true; label.TextAlign = ContentAlignment.MiddleLeft; label.Margin = Padding.Empty;
			input.Dock = DockStyle.Fill; input.Margin = new Padding(0, 7, 8, 0);
			browse.Dock = DockStyle.Fill; browse.Margin = new Padding(0, 2, 0, 2); browse.Image = null; browse.Text = "浏览…";
			table.Controls.Add(label, 0, 0); table.Controls.Add(input, 1, 0); table.Controls.Add(browse, 2, 0);
			foreach (Control c in picker.Controls) c.Visible = false;
			picker.Controls.Add(table); picker.Height = 44;
			if (picker is UserControl uc) uc.AutoScaleMode = AutoScaleMode.None;
		}

		internal static Control Field(string title, Control input) {
			if (input == null) return null;
			var row = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top, Margin = Padding.Empty };
			row.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 144)); row.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			row.Controls.Add(new Label { Text = title, Font = WorkspaceTheme.Body, ForeColor = WorkspaceTheme.Secondary, Dock = DockStyle.Fill, AutoSize = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 4, 12, 4) }, 0, 0);
			input.Dock = DockStyle.Top; input.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right; input.Margin = new Padding(0, 4, 0, 4); input.Visible = true;
			if (input is NumericUpDown) { input.Dock = DockStyle.None; input.Anchor = AnchorStyles.Top | AnchorStyles.Left; input.Width = 120; }
			row.Controls.Add(input, 1, 0); return row;
		}

		// Reflow legacy option panels without moving radio buttons into different parents.
		internal static void ReflowOptions(Control container) {
			var items = container.Controls.Cast<Control>().Where(c => !(c is HScrollBar) && !(c is VScrollBar)).OrderBy(c => c.Top).ThenBy(c => c.Left).ToArray();
			if (items.Length == 0) return;
			foreach (var group in items.OfType<GroupBox>()) ReflowOptions(group);
			var rows = new List<List<Control>>(); int previous = Int32.MinValue;
			foreach (var c in items) {
				bool block = c is GroupBox || c is ListView || c is DataGridView || c is ToolStrip || c is SplitContainer || c is TabControl || c is TextBox t && t.Multiline;
				if (rows.Count == 0 || block || Math.Abs(c.Top - previous) > 14 || rows.Last().Any(v => v is GroupBox || v is ListView || v is DataGridView || v is ToolStrip || v is TextBox tb && tb.Multiline)) rows.Add(new List<Control>());
				rows.Last().Add(c); previous = c.Top;
			}
			bool layoutBusy = false;
			Action layout = () => {
				if (layoutBusy || container.IsDisposed || container.ClientSize.Width < 100) return;
				layoutBusy = true; container.SuspendLayout();
				int width = Math.Max(160, container.ClientSize.Width - 32), y = container is GroupBox ? 28 : 12;
				foreach (var row in rows) {
					int x = 12, rowHeight = 28;
					foreach (var c in row) {
						if (c.IsDisposed) continue;
						c.Dock = DockStyle.None; c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
						bool block = c is GroupBox || c is ListView || c is DataGridView || c is ToolStrip || c is SplitContainer || c is TextBox t && t.Multiline;
						if (block) { c.Width = width; if (c is ListView || c is DataGridView) c.Height = 200; }
						else if (c is Label || c is CheckBox || c is RadioButton) {
							c.AutoSize = true; c.MaximumSize = new Size(width, 0); c.Size = c.GetPreferredSize(new Size(width, 0));
						}
						else if (c is NumericUpDown) c.Width = 88;
						else if (c is ComboBox || c is TextBox) c.Width = Math.Min(width, Math.Max(120, Math.Min(280, c.Width)));
						if (x > 12 && x + c.Width > width + 12) { y += rowHeight + 8; x = 12; rowHeight = 28; }
						c.Location = new Point(x, y); x += c.Width + 12; rowHeight = Math.Max(rowHeight, c.Height);
					}
					y += rowHeight + 12;
					}
				if (container is GroupBox) container.Height = y + 4;
				if (container is ScrollableControl scroll) { scroll.AutoScroll = true; scroll.AutoScrollMinSize = new Size(0, y); }
				container.ResumeLayout(); layoutBusy = false;
			};
			container.SizeChanged += (s, e) => layout(); layout();
		}

		internal static void Apply(FunctionControl control) {
			if (control is FrontPageControl || control is AboutControl || Find(control, "WorkflowPage") != null) return;
			WorkspaceTheme.Apply(control);
			var type = control.GetType().Name;
			if (type == "EditorControl" || type == "DocumentInspectorControl") {
				control.Padding = new Padding(12);
				return;
			}
			var toolkit = Toolkit.ForControl(type);
			if (toolkit == null) return;
			// Capture controls before reparenting; event handlers keep their original instances.
			var map = Descendants(control).Where(c => !String.IsNullOrEmpty(c.Name)).GroupBy(c => c.Name).ToDictionary(g => g.Key, g => g.First());
			Func<string, Control> get = name => map.TryGetValue(name, out Control value) ? value : null;
			Action<string> hide = name => { var c = get(name); if (c != null) c.Visible = false; };
			var page = new WorkflowPage(toolkit.Name, toolkit.ShortDescription);
			var files = page.Section("01", "选择文件", type == "MergerControl" ? "按列表顺序合并，可拖动调整文件顺序" : "添加文件，或将 PDF 拖到文件输入框和列表");
			var source = get("_SourceFileControl");
			if (source != null) { NormalizePicker(source); files.Add(source, 44); }
			var toolbar = get("_MainToolbar");
			if (toolbar != null) files.Add(toolbar, 36);
			var list = get("_ItemList");
			if (list != null) files.Add(list, 216);
			var settings = page.Section("02", type == "AutoBookmarkControl" ? "自动处理" : "常用设置");
			var advanced = page.Section("", type == "AutoBookmarkControl" ? "手动规则与 XML（高级）" : "高级选项与说明", type == "AutoBookmarkControl" ? "一键生成无需调整；以下设置仅用于旧版 XML 导出" : "保留全部处理选项，展开后调整", true);
			var tabs = get("tabControl1") as TabControl;
			var bookmark = get("_BookmarkControl"); if (bookmark != null) NormalizePicker(bookmark);
			var target = get("_TargetPdfFile") ?? get("_TargetFileControl"); if (target != null) NormalizePicker(target);
			Control picker = target;
			if (type == "ExtractPageControl") {
				settings.Add(Field("页码范围", get("_ExtractPageRangeBox"))); hide("label3");
				settings.Add(Field("拆分方式", get("_SeparatingModeBox"))); hide("label1");
				settings.Add(Field("每份页数", get("_SeperateByPageNumberBox"))); hide("label4"); hide("label5");
				settings.Add(new Label { Text = "留空表示全部页面；例如 1-5,8,10-12", AutoSize = true, Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Muted });
				advanced.Add(Field("排除页码", get("_ExcludePageRangeBox"))); hide("label2");
			}
			else if (type == "ExtractImageControl" || type == "RenderImageControl") {
				settings.Add(Field("页码范围", get("_ExtractPageRangeBox"))); hide("label3");
				settings.Add(new Label { Text = type == "ExtractImageControl" ? "提取 PDF 内嵌的原始图片，页面上的文字与排版不会转成图片" : "将完整 PDF 页面渲染为图片，包含文字、图像与页面排版", Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Secondary, AutoSize = true });
				var folder = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Top };
				folder.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); folder.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
				var path = get("_TargetBox"); var browse = get("_BrowseTargetPdfButton") as Button;
				if (path != null && browse != null) { path.Dock = DockStyle.Fill; path.Margin = new Padding(0, 6, 8, 0); browse.Dock = DockStyle.Fill; browse.Height = 36; browse.Image = null; folder.Controls.Add(path, 0, 0); folder.Controls.Add(browse, 1, 0); }
				picker = Field("输出位置", folder);
				settings.Add(get("_AutoOutputDirBox")); settings.Add(get("_RenderToPdfBox"));
				if (type == "RenderImageControl") {
					settings.Add(Field("图片格式", get("_ImageFormatBox"))); hide("label7");
					settings.Add(Field("分辨率 (DPI)", get("_ResolutionBox"))); hide("label1"); hide("label13");
				}
			}
			else if (type == "AutoBookmarkControl") {
				settings.Add(new Label { Text = "文字版、扫描版、混合版均使用下方同一个按钮。自动识别标题并直接写入新 PDF，无需导出、合并或导入 XML。", Font = WorkspaceTheme.Body, ForeColor = WorkspaceTheme.Secondary, AutoSize = true, MaximumSize = new Size(720, 0) });
				settings.Add(get("_SmartResultLabel"));
				advanced.Add(Field("页码范围", get("_PageRangeBox"))); hide("label3");
				advanced.Add(Field("标题最小字号", get("_TitleSizeThresholdBox"))); hide("label2");
				var legacyExport = get("_ExportBookmarkButton"); if (legacyExport != null) { legacyExport.Text = "仅导出 XML 书签（高级）"; advanced.Add(legacyExport, 40); }
				picker = new Label { Text = "点击生成后，先选择新 PDF 的保存位置再开始处理。批量处理先选文件夹；原文件保留，已有文件不覆盖。", AutoSize = true, Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Secondary, MaximumSize = new Size(720, 0) };
			}
			else if (type == "OcrControl") {
				settings.Add(Field("识别语言", get("_OcrLangBox"))); hide("label13");
				settings.Add(Field("页码范围", get("_PageRangeBox"))); hide("label3");
				settings.Add(new Label { Text = Processor.ModiOcr.ModiInstalled ? "识别引擎已就绪" : "尚未安装 Microsoft Office MODI 识别引擎，安装后重启程序即可识别", Font = WorkspaceTheme.Small, ForeColor = Processor.ModiOcr.ModiInstalled ? WorkspaceTheme.Secondary : WorkspaceTheme.Error, AutoSize = true });
				advanced.Add(Field("尺寸量化因数", get("_QuantitiveFactorBox")));
				settings.Add(bookmark, 44); bookmark = null;
			}
			else if (type == "MergerControl") {
				settings.Add(get("_IndividualMergerModeBox"));
				settings.Add(new Label { Text = "默认按顺序合并全部文件；可在列表中设置各文件的页码范围与书签", Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Secondary, AutoSize = true });
			}
			else if (type == "RenameControl") {
				var caption = Descendants(target).OfType<Label>().FirstOrDefault(); if (caption != null) caption.Text = "文件名模板";
				settings.Add(get("_KeepSourceFileBox")); settings.Add(get("_TestRenameButton"), 36);
				settings.Add(new Label { Text = "先预览新文件名，再执行重命名；文件名模板支持原文档属性与替代符", AutoSize = true, Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Secondary });
			}
			else { settings.Add(get("_ActionsBox"), 112); }
			if (bookmark != null) advanced.Add(bookmark, 44);
			foreach (var name in new[] { "_AutoClearListBox", "_ConfigButton", "_InfoConfigButton" }) { var item = get(name); if (item != null) advanced.Add(item, item is Button ? 36 : 0); }
			if (tabs != null) {
				foreach (TabPage tab in tabs.TabPages) ReflowOptions(tab);
				tabs.Font = WorkspaceTheme.Small; advanced.Add(tabs, 340);
			}
			var primary = control.DefaultButton;
			if (primary != null) primary.Text = toolkit.ActionText;
			Control secondary = type == "AutoBookmarkControl" ? get("_OpenSmartOutputButton") : type == "OcrControl" ? get("_ImportOcrResultButton") : type == "InfoExchangerControl" ? get("_ExportBookmarkButton") : null;
			if (secondary is WorkspaceActionButton ab) ab.SecondaryAction = true;
			page.Output(picker, primary, secondary);
			foreach (Control remaining in control.Controls) remaining.Visible = false;
			control.Controls.Add(page); page.BringToFront();
		}
	}
}
