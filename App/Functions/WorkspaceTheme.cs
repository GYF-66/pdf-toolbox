using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PDFPatcher.Functions
{
	// Codex-inspired quiet workspace. Adapted using unslop by Damir Sokolovsky, CC BY 4.0.
	internal static class WorkspaceTheme
	{
		internal static Color Background => SystemInformation.HighContrast ? SystemColors.Control : Color.White;
		internal static Color Sidebar => SystemInformation.HighContrast ? SystemColors.Control : Color.FromArgb(247, 247, 248);
		internal static Color Surface => SystemInformation.HighContrast ? SystemColors.Window : Color.White;
		internal static Color Ink => SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(36, 36, 36);
		internal static Color Secondary => SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(86, 86, 86);
		internal static Color Muted => SystemInformation.HighContrast ? SystemColors.GrayText : Color.FromArgb(112, 112, 112);
		internal static Color Border => SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(231, 231, 231);
		internal static Color Accent => SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(32, 32, 32);
		internal static Color Selection => SystemInformation.HighContrast ? SystemColors.Highlight : Color.FromArgb(233, 233, 234);
		internal static Color Error => SystemInformation.HighContrast ? SystemColors.WindowText : Color.FromArgb(167, 42, 42);
		internal static readonly Font Body = MakeFont(10);
		internal static readonly Font Small = MakeFont(9);
		internal static readonly Font Heading = MakeFont(19);
		internal static readonly Font Section = MakeFont(11, FontStyle.Bold);

		internal static Font MakeFont(float size, FontStyle style = FontStyle.Regular) {
			foreach (var name in new[] { "Microsoft YaHei UI", "Microsoft YaHei", "Segoe UI" }) {
				var font = new Font(name, size, style, GraphicsUnit.Point);
				if (font.Name == name) return font;
				font.Dispose();
			}
			return new Font(SystemFonts.MessageBoxFont.FontFamily, size, style);
		}

		internal static int Scale(Control control, int value) {
			using (var g = control.CreateGraphics()) return (int)Math.Round(value * g.DpiX / 96f);
		}

		internal static void Apply(Control root) {
			if (root is Button button) {
				button.Font = Body;
				button.FlatStyle = FlatStyle.Flat;
				button.FlatAppearance.BorderColor = Border;
				button.FlatAppearance.MouseOverBackColor = Selection;
				button.FlatAppearance.MouseDownBackColor = Border;
				button.UseVisualStyleBackColor = false;
				button.BackColor = Surface;
				button.ForeColor = Ink;
				if (button is EnhancedGlassButton.GlassButton glass) glass.AnimateGlow = false;
			}
			else if (root is ToolStrip strip) {
				strip.Font = Small;
				strip.BackColor = Surface;
				strip.ForeColor = Ink;
				strip.Renderer = new ToolStripProfessionalRenderer(new WorkspaceColors());
				strip.GripStyle = ToolStripGripStyle.Hidden;
				foreach (ToolStripItem item in strip.Items) {
					item.Font = Small;
					item.ForeColor = Ink;
					if (item is ToolStripDropDownItem drop) Apply(drop.DropDown);
				}
			}
			else if (root is ListView list) {
				list.Font = Body;
				list.BackColor = Surface;
				list.ForeColor = Ink;
				list.BorderStyle = BorderStyle.None;
				list.HideSelection = false;
				if (list is BrightIdeasSoftware.ObjectListView olv) {
					// Keep the library's native image-list metrics; resizing its keyed
					// legacy lists can fail in ObjectListView 2.9.1 on Framework 4.
					olv.EmptyListMsgFont = Body;
					olv.EmptyListMsg = "添加 PDF 文件，或将文件拖到这里";
				}
			}
			else if (root is DataGridView grid) {
				grid.Font = Body;
				grid.BackgroundColor = Surface;
				grid.BorderStyle = BorderStyle.None;
				grid.GridColor = Border;
				grid.RowTemplate.Height = Scale(root, 32);
				grid.EnableHeadersVisualStyles = false;
				grid.ColumnHeadersDefaultCellStyle.BackColor = Background;
				grid.ColumnHeadersDefaultCellStyle.ForeColor = Secondary;
			}
			else if (root is TextBoxBase || root is ComboBox || root is NumericUpDown) {
				root.Font = Body;
				root.BackColor = Surface;
				root.ForeColor = Ink;
			}
			else if (root is Label || root is CheckBox || root is RadioButton || root is GroupBox) {
				root.Font = Body;
				root.ForeColor = Ink;
			}
			else if (root is Form || root is UserControl || root is TabPage) {
				root.BackColor = Surface;
				root.ForeColor = Ink;
			}
			foreach (Control child in root.Controls) Apply(child);
		}

		internal static Button Button(string text, EventHandler action, bool primary = false) {
			Button b = primary ? new WorkspaceActionButton() : new Button();
			b.Text = text;
			b.AutoSize = true;
			b.MinimumSize = new Size(88, 36);
			b.Padding = new Padding(12, 4, 12, 4);
			Apply(b);
			if (action != null) b.Click += action;
			return b;
		}

		// Dialogs retain their measured typography and control positions.
		internal static void ApplyDialog(Form form) {
			form.BackColor = Surface; form.ForeColor = Ink;
			foreach (var c in WorkspaceLayout.Descendants(form)) {
				if (c is TabPage || c is UserControl) c.BackColor = Surface;
				if (c is Button b) { b.FlatStyle = FlatStyle.Flat; b.FlatAppearance.BorderColor = Border; b.FlatAppearance.MouseOverBackColor = Selection; b.BackColor = Surface; b.ForeColor = Ink; b.UseVisualStyleBackColor = false; }
			}
		}

		sealed class WorkspaceColors : ProfessionalColorTable
		{
			public override Color ToolStripGradientBegin => Surface;
			public override Color ToolStripGradientMiddle => Surface;
			public override Color ToolStripGradientEnd => Surface;
			public override Color MenuStripGradientBegin => Surface;
			public override Color MenuStripGradientEnd => Surface;
			public override Color ImageMarginGradientBegin => Surface;
			public override Color ImageMarginGradientMiddle => Surface;
			public override Color ImageMarginGradientEnd => Surface;
			public override Color MenuItemSelected => Selection;
			public override Color MenuItemBorder => Border;
			public override Color MenuBorder => Border;
			public override Color ButtonSelectedGradientBegin => Selection;
			public override Color ButtonSelectedGradientMiddle => Selection;
			public override Color ButtonSelectedGradientEnd => Selection;
			public override Color ButtonCheckedGradientBegin => Selection;
			public override Color ButtonCheckedGradientMiddle => Selection;
			public override Color ButtonCheckedGradientEnd => Selection;
		}
	}

	internal sealed class WorkspaceActionButton : EnhancedGlassButton.GlassButton
	{
		bool _hover, _down;
		internal bool SecondaryAction { get; set; }
		protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); }
		protected override void OnMouseLeave(EventArgs e) { _hover = _down = false; Invalidate(); }
		protected override void OnMouseDown(MouseEventArgs e) { _down = true; base.OnMouseDown(e); Invalidate(); }
		protected override void OnMouseUp(MouseEventArgs e) { _down = false; base.OnMouseUp(e); Invalidate(); }
		protected override void OnPaint(PaintEventArgs e) {
			var background = !Enabled ? WorkspaceTheme.Border : SecondaryAction ? WorkspaceTheme.Surface : WorkspaceTheme.Accent;
			if (Enabled && _hover) background = SecondaryAction ? WorkspaceTheme.Selection : Color.FromArgb(56, 56, 56);
			if (Enabled && _down) background = SecondaryAction ? WorkspaceTheme.Border : Color.FromArgb(16, 16, 16);
			e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
			e.Graphics.Clear(Parent?.BackColor ?? WorkspaceTheme.Surface);
			using (var shape = new GraphicsPath()) {
				int d = Math.Min(16, Math.Min(Width - 1, Height - 1));
				shape.AddArc(0, 0, d, d, 180, 90); shape.AddArc(Width - d - 1, 0, d, d, 270, 90);
				shape.AddArc(Width - d - 1, Height - d - 1, d, d, 0, 90); shape.AddArc(0, Height - d - 1, d, d, 90, 90); shape.CloseFigure();
				using (var fill = new SolidBrush(background)) e.Graphics.FillPath(fill, shape);
				if (SecondaryAction) using (var p = new Pen(WorkspaceTheme.Border)) e.Graphics.DrawPath(p, shape);
			}
			TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, !Enabled ? WorkspaceTheme.Muted : SecondaryAction ? WorkspaceTheme.Ink : SystemColors.HighlightText, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
			if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -4, -4), ForeColor, background);
		}
	}
}
