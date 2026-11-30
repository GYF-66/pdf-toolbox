using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using PDFPatcher.Common;
using PDFPatcher.Functions;

namespace PDFPatcher
{
	[ToolboxItem(false)]
	sealed partial class FrontPageControl : FunctionControl, ITabContent
	{
		readonly TableLayoutPanel _recent;
		public override string FunctionName => "工作台";
		public override Bitmap IconImage => Properties.Resources.HomePage;
		bool ITabContent.CanClose => false;
		public FrontPageControl() {
			Name = "FrontPageControl"; AutoScaleMode = AutoScaleMode.None; BackColor = WorkspaceTheme.Background; AllowDrop = true;
			var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
			var page = Stack(); page.Padding = new Padding(40, 40, 40, 24);
			page.Controls.Add(Label("从一份 PDF 开始", WorkspaceTheme.MakeFont(25), WorkspaceTheme.Ink));
			var intro = Label("整理页面、编辑书签，或把多份文档合在一起", WorkspaceTheme.Body, WorkspaceTheme.Secondary); intro.Margin = new Padding(0, 12, 0, 28); page.Controls.Add(intro);
			var start = new Panel { Height = 140, Dock = DockStyle.Top, BackColor = WorkspaceTheme.Surface, Margin = new Padding(0, 0, 0, 28) };
			start.Paint += (s,e) => { using(var p = new Pen(WorkspaceTheme.Border)) e.Graphics.DrawRectangle(p,0,0,start.Width-1,start.Height-1); };
			var open = WorkspaceTheme.Button("打开 PDF(&O)", (s, e) => ExecuteCommand(Commands.Open), true); open.Location = new Point(20, 20); open.Size = new Size(156, 40); start.Controls.Add(open);
			var hint = Label("将文件拖到这里，也可以直接开始", WorkspaceTheme.Body, WorkspaceTheme.Secondary); hint.Location = new Point(20, 76); start.Controls.Add(hint);
			var privacy = Label("文件在本机处理", WorkspaceTheme.Small, WorkspaceTheme.Muted); privacy.Location = new Point(20, 106); start.Controls.Add(privacy); page.Controls.Add(start);
			var columns = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2, Margin = Padding.Empty };
			columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58)); columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
			var tools = Stack(); tools.Margin = new Padding(0, 0, 32, 0);
			var toolsTitle = Label("常用工具", WorkspaceTheme.Section, WorkspaceTheme.Ink); toolsTitle.Margin = new Padding(0, 0, 0, 12); tools.Controls.Add(toolsTitle);
			foreach (var id in new[] { "Merger", "ExtractPages", "Editor", "RenderPages", "Patcher" }) {
				var toolkit = Toolkit.Get(id); var row = new Panel { Height = 64, Dock = DockStyle.Top, Margin = new Padding(0, 0, 0, 4) };
				var button = WorkspaceTheme.Button(toolkit.Name, (s, e) => AppContext.MainForm.SelectFunctionList((Function)Enum.Parse(typeof(Function), toolkit.Identifier)));
				button.Name = "Home_" + toolkit.Identifier; button.Dock = DockStyle.Top; button.Height = 32; button.AutoSize = false; button.FlatAppearance.BorderSize = 0; button.TextAlign = ContentAlignment.MiddleLeft; button.Padding = Padding.Empty; button.Image = WorkspaceIcons.Create(toolkit.Icon); button.ImageAlign = ContentAlignment.MiddleLeft; button.TextImageRelation = TextImageRelation.ImageBeforeText;
				var desc = Label(toolkit.ShortDescription, WorkspaceTheme.Small, WorkspaceTheme.Muted); desc.AutoSize = false; desc.AutoEllipsis = true; desc.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right; desc.Location = new Point(26, 36); desc.Size = new Size(280, 24);
				row.Controls.Add(desc); row.Controls.Add(button); tools.Controls.Add(row);
			}
			var recentPanel = Stack(); recentPanel.Padding = new Padding(8, 0, 0, 0);
			var title = Label("最近文件", WorkspaceTheme.Section, WorkspaceTheme.Ink); title.Margin = new Padding(0, 0, 0, 16); recentPanel.Controls.Add(title);
			_recent = Stack(); recentPanel.Controls.Add(_recent);
			var cleanup = WorkspaceTheme.Button("清理失效记录", (s, e) => ExecuteCommand(Commands.CleanUpInexistentFiles)); cleanup.Dock = DockStyle.Top; cleanup.FlatAppearance.BorderSize = 0; cleanup.TextAlign = ContentAlignment.MiddleLeft; cleanup.Padding = Padding.Empty; cleanup.Font = WorkspaceTheme.Small; recentPanel.Controls.Add(cleanup);
			columns.Controls.Add(tools, 0, 0); columns.Controls.Add(recentPanel, 1, 0); page.Controls.Add(columns);
			var foot = Label("更多处理能力，请从左侧工具中选择", WorkspaceTheme.Small, WorkspaceTheme.Muted); foot.Margin = new Padding(0, 20, 0, 0); page.Controls.Add(foot);
			scroll.Controls.Add(page); Controls.Add(scroll);
			RecentFileItemClicked = (s, e) => AppContext.MainForm.OpenFileWithEditor(e.ClickedItem.ToolTipText); RefreshContent();
		}
		static TableLayoutPanel Stack() { var t = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1, Margin = Padding.Empty }; t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); return t; }
		static Label Label(string text, Font font, Color color) => new Label { Text = text, Font = font, ForeColor = color, AutoSize = true, Margin = Padding.Empty };
		public override void ExecuteCommand(string commandName, params string[] parameters) {
			if (commandName == Commands.Open) { var path = AppContext.MainForm.ShowPdfFileDialog(); if (path != null) AppContext.MainForm.OpenFileWithEditor(path); return; }
			if (commandName == Commands.CleanUpInexistentFiles) { AppContext.CleanUpInexistentFiles(AppContext.Recent.SourcePdfFiles); AppContext.CleanUpInexistentFiles(AppContext.Recent.InfoDocuments); AppContext.CleanUpInexistentFolders(AppContext.Recent.Folders); RefreshContent(); return; }
			base.ExecuteCommand(commandName, parameters);
		}
		protected override void OnDragEnter(DragEventArgs e) { base.OnDragEnter(e); e.FeedbackDragFileOver(Constants.FileExtensions.PdfAndAllBookmarkExtension); }
		protected override void OnDragDrop(DragEventArgs e) { base.OnDragDrop(e); foreach (var path in e.DropFileOver(Constants.FileExtensions.PdfAndAllBookmarkExtension)) AppContext.MainForm.OpenFileWithEditor(path); }
		internal override void OnSelected() { base.OnSelected(); RefreshContent(); }
		public override void SetupCommand(ToolStripItem item) { if (item.Name == Commands.Close || item.Name == Commands.Action) EnableCommand(item, false, true); base.SetupCommand(item); }
		void RefreshContent() {
			foreach (var c in _recent.Controls.Cast<Control>().ToArray()) c.Dispose(); _recent.RowStyles.Clear(); _recent.RowCount = 0;
			if (AppContext.Recent.SourcePdfFiles.Count == 0) { var empty = Label("还没有打开过文件\n打开 PDF 后，可在这里继续处理", WorkspaceTheme.Small, WorkspaceTheme.Muted); empty.Margin = new Padding(0, 4, 0, 16); _recent.Controls.Add(empty); return; }
			foreach (var name in AppContext.Recent.SourcePdfFiles.Take(6)) {
				var path = name; var exists = File.Exists(path);
				var button = WorkspaceTheme.Button(Path.GetFileName(path), (s, e) => AppContext.MainForm.OpenFileWithEditor(path));
				button.Dock = DockStyle.Top; button.Enabled = exists; button.AutoEllipsis = true; button.AutoSize = false; button.Height = 32; button.FlatAppearance.BorderSize = 0; button.TextAlign = ContentAlignment.MiddleLeft; button.Padding = Padding.Empty; button.AccessibleDescription = path; _recent.Controls.Add(button);
				var location = Label(exists ? Path.GetDirectoryName(path) : "文件已移动或删除", WorkspaceTheme.Small, WorkspaceTheme.Muted); location.AutoSize = false; location.AutoEllipsis = true; location.Height = 24; location.Dock = DockStyle.Top; location.Margin = new Padding(0, 0, 0, 8); _recent.Controls.Add(location);
			}
		}
	}
}
