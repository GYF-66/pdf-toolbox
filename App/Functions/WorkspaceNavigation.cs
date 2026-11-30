using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace PDFPatcher.Functions
{
	internal static class WorkspaceIcons
	{
		internal static Bitmap Create(string resource, int size = 18) {
			var result = new Bitmap(size, size);
			using (var g = Graphics.FromImage(result))
			using (var pen = new Pen(WorkspaceTheme.Secondary, 1.4f))
			using (var erase = new SolidBrush(WorkspaceTheme.Sidebar)) {
				g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias; g.ScaleTransform(size / 18f, size / 18f);
				pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
				switch (resource) {
					case "HomePage": g.DrawLines(pen, new[] { new Point(2,8),new Point(9,2),new Point(16,8) }); g.DrawLines(pen,new[]{new Point(4,7),new Point(4,15),new Point(14,15),new Point(14,7)}); break;
					case "AppOptions": for(int y=4;y<=14;y+=5) { g.DrawLine(pen,2,y,16,y); g.FillRectangle(erase, y==9?10:5,y-2,4,4); g.DrawEllipse(pen,y==9?10:5,y-2,4,4); } break;
					case "About": g.DrawEllipse(pen,2,2,14,14); g.DrawLine(pen,9,8,9,13); g.DrawEllipse(pen,8.5f,5,1,1); break;
					case "Sidebar": g.DrawRectangle(pen,2,3,14,12); g.DrawLine(pen,7,3,7,15); break;
					case "Merger": g.DrawRectangle(pen,3,5,10,11); g.DrawLines(pen,new[]{new Point(6,2),new Point(16,2),new Point(16,13)}); g.DrawLine(pen,6,9,10,9); g.DrawLine(pen,8,7,8,11); break;
					case "ExtractImage": case "RenderDocument": g.DrawRectangle(pen,2,3,14,12); g.DrawEllipse(pen,5,6,2,2); g.DrawLines(pen,new[]{new Point(3,13),new Point(8,9),new Point(11,12),new Point(14,8)}); break;
					case "DocumentInspector": g.DrawEllipse(pen,3,2,9,9); g.DrawLine(pen,11,10,16,15); g.DrawLine(pen,5,6,10,6); break;
					case "Ocr": g.DrawLine(pen,2,6,2,2); g.DrawLine(pen,2,2,6,2); g.DrawLine(pen,12,2,16,2); g.DrawLine(pen,16,2,16,6); g.DrawLine(pen,2,12,2,16); g.DrawLine(pen,2,16,6,16); g.DrawLine(pen,12,16,16,16); g.DrawLine(pen,16,16,16,12); g.DrawLine(pen,6,6,12,6); g.DrawLine(pen,9,6,9,12); break;
					case "Rename": g.DrawLine(pen,2,13,16,13); g.DrawLine(pen,6,4,12,4); g.DrawLine(pen,9,4,9,10); g.DrawLine(pen,7,10,11,10); break;
					default:
						g.DrawLines(pen,new[]{new Point(4,2),new Point(11,2),new Point(15,6),new Point(15,16),new Point(4,16),new Point(4,2)});
						g.DrawLines(pen,new[]{new Point(11,2),new Point(11,6),new Point(15,6)});
						if(resource=="ExportInfoFile") { g.DrawLine(pen,2,10,11,10); g.DrawLines(pen,new[]{new Point(8,7),new Point(11,10),new Point(8,13)}); }
						else { g.DrawLine(pen,7,9,12,9); g.DrawLine(pen,7,12,11,12); } break;
				}
			}
			return result;
		}
	}

	internal sealed class WorkspaceNavigation : UserControl
	{
		readonly TableLayoutPanel _items;
		readonly Panel _searchPanel;
		readonly TextBox _search;
		readonly Label _brand;
		readonly Dictionary<Function, Button> _buttons = new Dictionary<Function, Button>();
		readonly List<Label> _groups = new List<Label>();
		readonly ToolTip _tips = new ToolTip();
		bool _compact;
		internal event Action<Function> FunctionSelected;
		internal WorkspaceNavigation() {
			Name = "WorkspaceNavigation"; Width = 240; Dock = DockStyle.Left; BackColor = WorkspaceTheme.Sidebar; AutoScaleMode = AutoScaleMode.None;
			var top = new Panel { Dock = DockStyle.Top, Height = 140, Padding = new Padding(16) };
			_brand = new Label { Text = Constants.AppName, AutoSize = true, Font = WorkspaceTheme.MakeFont(15), ForeColor = WorkspaceTheme.Ink, Location = new Point(16, 18) }; top.Controls.Add(_brand);
			_searchPanel = new Panel { Dock = DockStyle.Bottom, Height = 64 };
			_searchPanel.Controls.Add(new Label { Text = "查找工具", Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Muted, AutoSize = true, Dock = DockStyle.Top });
			_search = new TextBox { Name = "ToolSearch", Font = WorkspaceTheme.Body, Dock = DockStyle.Bottom, BorderStyle = BorderStyle.FixedSingle, AccessibleName = "查找工具" };
			_search.TextChanged += (s, e) => Filter(); _searchPanel.Controls.Add(_search); top.Controls.Add(_searchPanel);
			var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(8, 0, 8, 0) };
			_items = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 1 }; _items.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); scroll.Controls.Add(_items);
			Add(Function.FrontPage, "工作台", "HomePage");
			foreach (var group in Toolkit.Toolkits.Where(t => t.Identifier != "Options").GroupBy(t => t.Group)) {
				var label = new Label { Text = group.Key, Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Muted, AutoSize = true, Margin = new Padding(12, 12, 0, 6) };
				_groups.Add(label); _items.Controls.Add(label);
				foreach (var toolkit in group) Add((Function)Enum.Parse(typeof(Function), toolkit.Identifier), toolkit.Name, toolkit.Icon, toolkit.ShortDescription);
			}
			_items.Controls.Add(new Label { Name = "NoMatchingTools", Text = "没有匹配的工具", Font = WorkspaceTheme.Small, ForeColor = WorkspaceTheme.Muted, AutoSize = true, Margin = new Padding(12, 16, 0, 0), Visible = false });
			var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 116, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(8) };
			foreach (var entry in new[] { Tuple.Create(Function.Options, "程序设置", "AppOptions"), Tuple.Create(Function.About, "帮助与关于", "About") }) {
				var b = MakeButton(entry.Item2, entry.Item3); var function = entry.Item1; b.Click += (s, e) => FunctionSelected?.Invoke(function); bottom.Controls.Add(b);
			}
			var toggle = MakeButton("收起 / 展开侧栏", "Sidebar"); toggle.Name = "ToggleNavigation"; toggle.Click += (s, e) => SetCompact(!_compact); bottom.Controls.Add(toggle);
			Controls.Add(scroll); Controls.Add(bottom); Controls.Add(top);
			SizeChanged += (s, e) => { foreach (Control c in bottom.Controls) c.Width = Math.Max(32, ClientSize.Width - 16); };
		}
		Button MakeButton(string text, string resource) {
			var b = WorkspaceTheme.Button(text, null); b.Name = "Navigate_" + resource; b.Tag = text; b.AccessibleName = text; b.AutoSize = false; b.Size = new Size(208, 34); b.MinimumSize = new Size(32, 34); b.Padding = new Padding(12, 0, 4, 0); b.Margin = new Padding(0, 1, 0, 1); b.FlatAppearance.BorderSize = 0; b.TextAlign = ContentAlignment.MiddleLeft;
			b.BackColor = WorkspaceTheme.Sidebar; b.Image = WorkspaceIcons.Create(resource); b.ImageAlign = ContentAlignment.MiddleLeft; b.TextImageRelation = TextImageRelation.ImageBeforeText; _tips.SetToolTip(b, text); return b;
		}
		void Add(Function function, string text, string icon, string description = null) {
			var b = MakeButton(text, icon); b.Dock = DockStyle.Top; b.Click += (s, e) => FunctionSelected?.Invoke(function);
			_tips.SetToolTip(b, description ?? text); _buttons.Add(function, b); _items.Controls.Add(b);
		}
		void Filter() {
			int matches = 0;
			foreach (var item in _buttons) { var t = Toolkit.Get(item.Key.ToString()); bool visible = t == null || t.Matches(_search.Text); item.Value.Visible = visible; if (t != null && visible) matches++; }
			foreach (var label in _groups) label.Visible = !_compact && String.IsNullOrWhiteSpace(_search.Text);
			_items.Controls["NoMatchingTools"].Visible = matches == 0 && !String.IsNullOrWhiteSpace(_search.Text);
		}
		internal void Select(Function function) {
			foreach (var item in _buttons) { bool selected = item.Key == function; item.Value.BackColor = selected ? WorkspaceTheme.Selection : WorkspaceTheme.Sidebar; item.Value.ForeColor = selected ? SystemInformation.HighContrast ? SystemColors.HighlightText : WorkspaceTheme.Accent : WorkspaceTheme.Ink; }
		}
		internal void SetCompact(bool compact) {
			_compact = compact; Width = compact ? 56 : 240; _brand.Text = compact ? "PDF" : Constants.AppName; _brand.Font = compact ? WorkspaceTheme.Small : WorkspaceTheme.MakeFont(15); _searchPanel.Visible = !compact;
			foreach (var b in WorkspaceLayout.Descendants(this).OfType<Button>()) { b.Text = compact ? "" : b.Tag as string; b.ImageAlign = compact ? ContentAlignment.MiddleCenter : ContentAlignment.MiddleLeft; b.Padding = compact ? Padding.Empty : new Padding(12, 0, 4, 0); }
			Filter();
		}
		protected override void Dispose(bool disposing) { if (disposing) { _tips.Dispose(); foreach (var b in WorkspaceLayout.Descendants(this).OfType<Button>()) b.Image?.Dispose(); } base.Dispose(disposing); }
	}
}
