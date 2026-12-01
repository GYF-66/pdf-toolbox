using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

class SmartOutputOpenSmoke {
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    delegate bool EnumWindowsProc(IntPtr window, IntPtr argument);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool EnumThreadWindows(uint thread, EnumWindowsProc callback, IntPtr argument);
    [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr argument);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr window, StringBuilder value, int length);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr window, StringBuilder value, int length);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr window, uint message, IntPtr wparam, IntPtr lparam);
    [DllImport("user32.dll")] static extern int GetDlgCtrlID(IntPtr window);
    [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int AssocQueryString(uint flags, uint kind, string extension, string extra, StringBuilder value, ref uint length);
    static readonly List<string> Dialogs = new List<string>();
    static Form form;
    static Assembly app;
    static string destination;
    static int exit;
    static object Field(object instance, string name) { return instance.GetType().GetField(name, Flags).GetValue(instance); }
    static object Prop(object instance, string name) { var t = instance as Type ?? instance.GetType(); return t.GetProperty(name, Flags).GetValue(instance is Type ? null : instance, null); }
    static object Call(object instance, string name, params object[] args) {
        var t = instance as Type ?? instance.GetType();
        try { return t.GetMethods(Flags).First(x => x.Name == name && x.GetParameters().Length == args.Length).Invoke(instance is Type ? null : instance, args); }
        catch (TargetInvocationException error) { throw error.InnerException; }
    }
    static void Check(bool condition, string name) { if (!condition) throw new Exception("FAIL " + name); Console.WriteLine("PASS " + name); }
    static string Hash(string path) { using (var s = SHA256.Create()) using (var f = File.OpenRead(path)) return BitConverter.ToString(s.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); }
    static void Pump(int milliseconds) { var until = DateTime.UtcNow.AddMilliseconds(milliseconds); do { Application.DoEvents(); Thread.Sleep(10); } while (DateTime.UtcNow < until); }
    static List<Control> Editors() { return ((IEnumerable)Call(form, "GetOpenedDocumentEditors")).Cast<Control>().ToList(); }
    static Control SelectSmart() { return (Control)Call(form, "SelectFunctionList", Enum.Parse(app.GetType("PDFPatcher.Function"), "BookmarkGenerator")); }
    static void Capture(string name) { using (var bitmap = new Bitmap(form.Width, form.Height)) { form.DrawToBitmap(bitmap, new Rectangle(0, 0, bitmap.Width, bitmap.Height)); bitmap.Save(Path.Combine(destination, name + ".png")); } }
    static void DismissDialogs(object sender, EventArgs e) {
        EnumThreadWindows(GetCurrentThreadId(), (window, unused) => {
            var kind = new StringBuilder(256); GetClassName(window, kind, kind.Capacity);
            if (kind.ToString() != "#32770") return true;
            var texts = new List<string>();
            IntPtr okay = IntPtr.Zero;
            EnumChildWindows(window, (child, ignored) => { var text = new StringBuilder(4096); GetWindowText(child, text, text.Capacity); if (text.Length > 0) texts.Add(text.ToString()); if (GetDlgCtrlID(child) == 1) okay = child; return true; }, IntPtr.Zero);
            string message = String.Join(" | ", texts); Dialogs.Add(message); Console.WriteLine("DIALOG=" + message);
            if (okay != IntPtr.Zero) PostMessage(okay, 0x00F5, IntPtr.Zero, IntPtr.Zero);
            else PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero);
            return true;
        }, IntPtr.Zero);
    }
    [STAThread] static int Main(string[] args) {
        Console.OutputEncoding = Encoding.UTF8;
        try {
            destination = Path.GetFullPath(args[0]); Directory.CreateDirectory(destination);
            string input = Path.GetFullPath(Environment.GetEnvironmentVariable("PDF_TOOLBOX_SMOKE_INPUT")); string original = Hash(input);
            var association = new StringBuilder(32768); uint length = (uint)association.Capacity;
            int query = AssocQueryString(0, 2, ".pdf", "open", association, ref length);
            Console.WriteLine("PDF_ASSOCIATION_HRESULT=0x" + unchecked((uint)query).ToString("X8"));
            Console.WriteLine("PDF_ASSOCIATION_EXECUTABLE=" + association);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException); Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
            string exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pdf工具包.exe"); if (!File.Exists(exe)) exe = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PDFPatcher.exe");
            app = Assembly.LoadFrom(exe); var context = app.GetType("PDFPatcher.AppContext");
            form = (Form)Activator.CreateInstance(app.GetType("PDFPatcher.MainForm"));
            context.GetProperty("MainForm", Flags).SetValue(null, form, null); context.GetProperty("SaveAppSettings", Flags).SetValue(null, false, null);
            using (var dismiss = new System.Windows.Forms.Timer { Interval = 150 }) {
                dismiss.Tick += DismissDialogs; dismiss.Start();
                form.Shown += (s, e) => form.BeginInvoke((Action)(() => {
                    try { Run(input); Check(Hash(input) == original, "source_pdf_unchanged"); }
                    catch (Exception error) { Console.Error.WriteLine(error); exit = 1; }
                    finally { form.Close(); }
                }));
                Application.Run(form); form.Dispose();
            }
            Console.WriteLine("EXIT_STATUS=" + exit); return exit;
        } catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }
    static void Run(string input) {
        form.Text = "pdf工具包 [" + app.GetName().Version + "]"; form.Size = new Size(1280, 860);
        var smart = SelectSmart(); Pump(200);
        var field = smart.GetType().GetField("_lastSmartOutput", Flags); field.SetValue(smart, input);
        var button = (Button)Field(smart, "_OpenSmartOutputButton"); button.Enabled = true;
        Check(button.Visible, "open_generated_button_visible"); button.PerformClick(); Pump(300);
        var until = DateTime.UtcNow.AddSeconds(60);
        while (Editors().Any(x => (bool)Prop(x, "IsBusy"))) { Pump(50); if (DateTime.UtcNow > until) throw new Exception("Editor loading timed out"); }
        Pump(400);
        var editor = Editors().FirstOrDefault(x => String.Equals((string)Prop(x, "DocumentPath"), input, StringComparison.OrdinalIgnoreCase));
        Console.WriteLine("EDITOR_OPEN=" + (editor != null)); Console.WriteLine("DIALOG_COUNT=" + Dialogs.Count);
        if (editor == null) {
            Check(Dialogs.Any(x => x.Contains("打开生成文件时遇到问题")), "legacy_association_error_reproduced");
            Console.WriteLine("OUTCOME=EXTERNAL_ASSOCIATION_REQUIRED"); Capture("association-error-main"); return;
        }
        Check(Dialogs.Count == 0, "open_without_external_reader_or_error_dialog");
        int roots = ((IEnumerable)Prop(Field(editor, "_BookmarkBox"), "Roots")).Cast<object>().Count();
        Console.WriteLine("BOOKMARK_ROOTS=" + roots); Check(roots > 0, "generated_bookmarks_visible_in_editor"); Capture("internal-editor");
        SelectSmart(); Pump(100); button.PerformClick(); Pump(200);
        Check(Editors().Count(x => String.Equals((string)Prop(x, "DocumentPath"), input, StringComparison.OrdinalIgnoreCase)) == 1, "reopen_uses_existing_editor_tab");
        var report = Field(form, "_LogControl");
        ((Control)Field(report, "_OutputFileBox")).Text = input;
        Call(report, "OpenOutput", false); Pump(100);
        Call(report, "_LogBox_LinkClicked", null, new LinkClickedEventArgs(input)); Pump(100);
        Check(Dialogs.Count == 0, "task_output_and_pdf_log_link_use_internal_editor");
        SelectSmart(); Pump(100); field.SetValue(smart, Path.Combine(destination, "moved-output.pdf")); button.PerformClick(); Pump(100);
        Check(!button.Enabled && ((Label)Field(smart, "_SmartResultLabel")).Text.Contains("已被移动或删除"), "missing_output_has_clear_notice_and_disabled_button");
        Check(Dialogs.Count == 0, "no_unexpected_modal_dialogs"); Capture("missing-output-notice");
        Console.WriteLine("OUTCOME=INTERNAL_EDITOR_OPENED");
    }
}
