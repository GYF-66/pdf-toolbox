using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace PDFPatcher.Functions
{
	public partial class ReportControl : UserControl
	{
		internal enum TaskState { Ready, Running, Cancelling, Succeeded, CompletedWithErrors, Cancelled, Failed, CompletedWithNotice }
		internal TaskState State { get; private set; }
		internal int ErrorCount { get; private set; }
		readonly Label _StateLabel;
		readonly Button _OpenOutput, _OpenFolder, _Details;
		internal string StateText => _StateLabel.Text;
		public ReportControl() {
			InitializeComponent();
			SuspendLayout(); Controls.Clear(); AutoScaleMode = AutoScaleMode.None;
			Padding = new Padding(20, 12, 20, 12); BackColor = WorkspaceTheme.Surface;
			var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5 };
			layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
			layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
			layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
			var header = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
			header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
			_StateLabel = new Label { Text = "尚未开始任务", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = WorkspaceTheme.Section, AutoEllipsis = true };
			var actions = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };
			_OpenOutput = WorkspaceTheme.Button("打开输出", (s, e) => OpenOutput(false));
			_OpenFolder = WorkspaceTheme.Button("打开文件夹", (s, e) => OpenOutput(true));
			_Details = WorkspaceTheme.Button("收起日志", (s, e) => { bool show = !_LogBox.Visible; _LogBox.Visible = show; Height = show ? 296 : 180; _Details.Text = show ? "收起日志" : "展开日志"; });
			_CancelButton.AutoSize = true; _CancelButton.MinimumSize = new Size(88, 36); _CancelButton.Text = "返回"; _CancelButton.Image = null;
			actions.Controls.Add(_OpenOutput); actions.Controls.Add(_OpenFolder); actions.Controls.Add(_Details); actions.Controls.Add(_CancelButton);
			header.Controls.Add(_StateLabel, 0, 0); header.Controls.Add(actions, 1, 0); layout.Controls.Add(header, 0, 0);
			_InputFileBox.ReadOnly = _OutputFileBox.ReadOnly = true;
			layout.Controls.Add(WorkspaceLayout.Field("输入", _InputFileBox), 0, 1);
			layout.Controls.Add(WorkspaceLayout.Field("输出", _OutputFileBox), 0, 2);
			var progress = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 4 };
			progress.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72)); progress.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
			progress.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72)); progress.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
			progress.Controls.Add(new Label { Text = "当前进度", AutoSize = true }, 0, 0); progress.Controls.Add(_ProgressBar, 1, 0);
			progress.Controls.Add(new Label { Text = "总体进度", AutoSize = true }, 2, 0); progress.Controls.Add(_TotalProgressBar, 3, 0);
			_ProgressBar.Dock = _TotalProgressBar.Dock = DockStyle.Fill;
			layout.Controls.Add(progress, 0, 3); _LogBox.Dock = DockStyle.Fill; _LogBox.ReadOnly = true; _LogBox.BorderStyle = BorderStyle.FixedSingle;
			layout.Controls.Add(_LogBox, 0, 4); Controls.Add(layout); WorkspaceTheme.Apply(this); _StateLabel.Font = WorkspaceTheme.Section;
			_OpenOutput.Enabled = _OpenFolder.Enabled = false; ResumeLayout();
		}
		protected override void OnVisibleChanged(EventArgs e) {
			base.OnVisibleChanged(e);
			if (Visible && FindForm() != null) FindForm().AcceptButton = _CancelButton;
		}
		void _CancelButton_Click(object sender, EventArgs e) {
			if (!AppContext.MainForm.IsWorkerBusy) { Hide(); return; }
			if (State == TaskState.Cancelling) return;
			if (Common.FormHelper.YesNoBox("停止当前任务？已生成的文件会保留。") != DialogResult.Yes) return;
			State = TaskState.Cancelling; _StateLabel.Text = "正在停止，请等待当前操作结束";
			_CancelButton.Enabled = false; AppContext.MainForm.GetWorker().CancelAsync(); AppContext.Abort = true;
		}
		internal void SetGoal(int goalValue) { _ProgressBar.Value = 0; _ProgressBar.Maximum = Math.Max(1, goalValue); }
		internal void SetTotalGoal(int goalValue) { _TotalProgressBar.Value = 0; _TotalProgressBar.Maximum = Math.Max(1, goalValue); }
		internal void SetProgress(int p) { _ProgressBar.Value = Math.Max(0, Math.Min(_ProgressBar.Maximum, p)); }
		internal void IncrementProgress(int progress) { SetProgress(_ProgressBar.Value + progress); }
		internal void IncrementTotalProgress() { if (_TotalProgressBar.Value < _TotalProgressBar.Maximum) _TotalProgressBar.Value++; }
		internal void PrintMessage(string text, Tracker.Category category) {
			if (category == Tracker.Category.InputFile) { _InputFileBox.Text = text; return; }
			if (category == Tracker.Category.OutputFile) { _OutputFileBox.Text = text; return; }
			if (category == Tracker.Category.Error) ErrorCount++;
			_LogBox.SelectionColor = category == Tracker.Category.Error ? WorkspaceTheme.Error : WorkspaceTheme.Ink;
			_LogBox.AppendText(text + Environment.NewLine); _LogBox.ScrollToCaret();
		}
		internal void Reset() {
			State = TaskState.Running; ErrorCount = 0; _LogBox.Clear();
			_ProgressBar.Value = _TotalProgressBar.Value = 0; _InputFileBox.Clear(); _OutputFileBox.Clear();
			_StateLabel.Text = "正在处理"; _StateLabel.ForeColor = WorkspaceTheme.Ink;
			_CancelButton.Text = "停止任务"; _CancelButton.Enabled = true; _OpenOutput.Enabled = _OpenFolder.Enabled = false;
		}
		internal void Complete(Exception error = null, bool cancelled = false) {
			State = cancelled ? TaskState.Cancelled : error != null ? TaskState.Failed : ErrorCount > 0 ? TaskState.CompletedWithErrors : TaskState.Succeeded;
			if (error != null && !cancelled) PrintMessage(error.Message, Tracker.Category.Error);
			_StateLabel.Text = State == TaskState.Cancelled ? "任务已停止" : State == TaskState.Failed ? "处理失败，请查看日志" : State == TaskState.CompletedWithErrors ? "处理结束，含 " + ErrorCount + " 项错误" : "处理完成";
			_StateLabel.ForeColor = State == TaskState.Failed || State == TaskState.CompletedWithErrors ? WorkspaceTheme.Error : WorkspaceTheme.Ink;
			if (State == TaskState.Succeeded) { _ProgressBar.Value = _ProgressBar.Maximum; _TotalProgressBar.Value = _TotalProgressBar.Maximum; }
			_CancelButton.Text = "返回"; _CancelButton.Enabled = true;
			_OpenOutput.Enabled = File.Exists(_OutputFileBox.Text);
			_OpenFolder.Enabled = _OpenOutput.Enabled || Directory.Exists(_OutputFileBox.Text);
		}
		internal void CompletionNotice(string text) {
			State = TaskState.CompletedWithNotice;
			_StateLabel.Text = text;
			_StateLabel.ForeColor = WorkspaceTheme.Secondary;
		}
		void OpenOutput(bool folder) {
			var path = _OutputFileBox.Text; if (folder && File.Exists(path)) path = Path.GetDirectoryName(path);
			OpenPath(path);
		}
		void _LogBox_LinkClicked(object sender, LinkClickedEventArgs e) {
			OpenPath(e.LinkText);
		}
		void OpenPath(string path) {
			if (!File.Exists(path) && !Directory.Exists(path)) return;
			try {
				if (File.Exists(path) && String.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase)) AppContext.MainForm.OpenFileWithEditor(path);
				else System.Diagnostics.Process.Start(path);
			}
			catch (Exception ex) { Common.FormHelper.ErrorBox(ex.Message); }
		}
	}
}
