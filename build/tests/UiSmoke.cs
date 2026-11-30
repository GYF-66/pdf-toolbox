using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using iTextSharp.text;
using iTextSharp.text.pdf;

class UiSmoke
{
    static Assembly App;
    static Form Form;
    static string Out;
    const BindingFlags Flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static object Call(object obj, string method, params object[] args) {
        var type = obj as Type ?? obj.GetType();
        var m = type.GetMethods(Flags).First(x => x.Name == method && x.GetParameters().Length == args.Length);
        try { return m.Invoke(obj is Type ? null : obj, args); } catch(TargetInvocationException e) { throw new Exception("Invocation: "+method, e.InnerException); }
    }
    static object Field(object obj, string name) {
        var type = obj.GetType();
        while (type != null) { var f = type.GetField(name, Flags); if (f != null) return f.GetValue(obj); type = type.BaseType; }
        throw new Exception("Missing field " + name);
    }
    static object Prop(object obj, string name) { var type = obj as Type ?? obj.GetType(); return type.GetProperty(name, Flags).GetValue(obj is Type ? null : obj, null); }
    static void Set(object obj, string name, object value) { var type = obj as Type ?? obj.GetType(); type.GetProperty(name, Flags).SetValue(obj is Type ? null : obj, value, null); }
    static IEnumerable<Control> All(Control root) { foreach(Control c in root.Controls) { yield return c; foreach(var child in All(c)) yield return child; } }
    static void Pump(int ms) { var end = DateTime.UtcNow.AddMilliseconds(ms); do { Application.DoEvents(); Thread.Sleep(10); } while(DateTime.UtcNow < end); }
    static void Check(bool value, string name) { if(!value) throw new Exception("FAIL " + name); Console.WriteLine("PASS " + name); }
    static Control Select(string name) { var value = Enum.Parse(App.GetType("PDFPatcher.Function"), name); var c = (Control)Call(Form, "SelectFunctionList", value); Pump(100); return c; }
    static void Capture(string name) { using(var b = new Bitmap(Form.Width, Form.Height)) { Form.DrawToBitmap(b, new System.Drawing.Rectangle(0,0,b.Width,b.Height)); b.Save(Path.Combine(Out, name + ".png")); } }
    static void WaitWorker() { var end = DateTime.UtcNow.AddSeconds(45); while((bool)Prop(Form, "IsWorkerBusy")) { Pump(25); if(DateTime.UtcNow > end) throw new Exception("Worker timeout"); } Pump(200); }
    static void Fixture(string path) {
        using(var stream = File.Create(path)) using(var doc = new Document(PageSize.A4)) {
            var writer = PdfWriter.GetInstance(doc, stream); doc.AddTitle("Workspace regression"); doc.AddAuthor("PDFPatcher regression"); doc.Open();
            for(int n=1; n<=3; n++) { if(n>1) doc.NewPage(); doc.Add(new Paragraph("Fixture page " + n, FontFactory.GetFont(FontFactory.HELVETICA, 22))); doc.Add(new Paragraph("Page order and metadata must survive."));
                using(var bmp = new Bitmap(120,60)) { using(var g=Graphics.FromImage(bmp)) { g.Clear(Color.White); g.FillRectangle(Brushes.SteelBlue,10,10,80,35); } using(var mem = new MemoryStream()) { bmp.Save(mem, System.Drawing.Imaging.ImageFormat.Png); doc.Add(iTextSharp.text.Image.GetInstance(mem.ToArray())); } }
            }
            writer.Outlines = new List<Dictionary<string,object>> { new Dictionary<string,object> { {"Title","First section"}, {"Action","GoTo"}, {"Page","1 Fit"} }, new Dictionary<string,object> { {"Title","Last section"}, {"Action","GoTo"}, {"Page","3 Fit"} } };
        }
    }
    [STAThread] static int Main(string[] args) {
        int result=0;
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        Out=Path.GetFullPath(args[0]); Directory.CreateDirectory(Out);
            var appPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PDFPatcher.exe");
            if(!File.Exists(appPath))appPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pdf工具包.exe");
            App=Assembly.LoadFrom(appPath);
            var context=App.GetType("PDFPatcher.AppContext");
        Form=(Form)Activator.CreateInstance(App.GetType("PDFPatcher.MainForm")); Set(context,"MainForm",Form);
        Form.Shown += (sender,eventArgs)=>Form.BeginInvoke((Action)(()=>{
            try { RunChecks(args,context); }
            catch(Exception ex) { Console.Error.WriteLine(ex.GetType().FullName+": "+ex.Message+"\n"+ex.StackTrace); result=1; }
            finally { Form.Close(); }
        }));
        try { Application.Run(Form); }
        catch(Exception ex) { Console.Error.WriteLine(ex.GetType().FullName+": "+ex.Message+"\n"+ex.StackTrace); result=1; }
        finally { Form.Dispose(); }
        return result;
    }
    static void RunChecks(string[] args,Type context) {
            Set(context,"SaveAppSettings",false);
            Control.CheckForIllegalCrossThreadCalls=true;
            Console.WriteLine("ASYNC_CONTEXT="+SynchronizationContext.Current.GetType().Name);
            bool modern=App.GetType("PDFPatcher.Functions.WorkspaceTheme")!=null;
            Console.WriteLine("UI_MODE=" + (modern?"WORKSPACE":"LEGACY"));
            Form.Text=(modern?"pdf工具包":"PDF 补丁丁")+" ["+App.GetName().Version+"]";
            Form.Size=new Size(1280,860); Select("FrontPage"); Capture("home");
            string[] functions={"Patcher","Merger","BookmarkGenerator","ExtractPages","ExtractImages","RenderPages","Ocr","Rename","InfoExchanger","Editor","Inspector"};
            foreach(var name in functions) {
                var c=Select(name); Check(c.Visible,"open_"+name);
                var button=(Button)Prop(c,"DefaultButton"); if(button!=null) Check(button.Visible && button.Width>80,"action_"+name);
                if(modern && name!="Editor" && name!="Inspector") {
                    Check(All(c).Any(x=>x.Name=="WorkflowPage"),"workflow_"+name);
                    foreach(var section in All(c).Where(x=>x.GetType().Name=="WorkflowSection").ToArray()) Call(section,"SetExpanded",true); Pump(50);
                    var source=All(c).FirstOrDefault(x=>x.GetType().Name=="SourceFileControl");
                    if(source!=null) Check(source.Visible,"source_"+name);
                    foreach(var section in All(c).Where(x=>x.GetType().Name=="WorkflowSection").ToArray()) { if(!(bool)Prop(section,"Expanded")) throw new Exception("Expand failed"); }
                }
                if(name=="RenderPages" || name=="Merger") Capture(name);
            }
            var fixture=Path.GetFullPath(args[1]); Directory.CreateDirectory(Path.GetDirectoryName(fixture)); if(!File.Exists(fixture)) Fixture(fixture);
            Call(Form,"OpenFileWithEditor",Activator.CreateInstance(App.GetType("PDFPatcher.Common.FilePath"),new object[]{fixture})); Pump(400); WaitWorker(); Capture("editor");
            var extract=Select("ExtractPages");
            Call(extract,"ExecuteCommand","OpenFile",new string[]{fixture});
            Check(((Control)Field(extract,"_SourceFileControl")).Text==fixture,"open_file_after_reparent");
            var output=Path.Combine(Out,"selected.pdf"); ((Control)Field(extract,"_TargetFileControl")).Text=output;
            ((TextBox)Field(extract,"_ExtractPageRangeBox")).Text="1,3";
            ((CheckBox)Field(extract,"_NumberFileNamesBox")).Checked=false;
            Capture("extract");
            ((Button)Prop(extract,"DefaultButton")).PerformClick(); WaitWorker();
            Check(File.Exists(output),"extract_output");
            using(var reader=new PdfReader(output)) {
                Check(reader.NumberOfPages==2,"extract_page_count_2");
                Check(iTextSharp.text.pdf.parser.PdfTextExtractor.GetTextFromPage(reader,1).Contains("page 1"),"extract_order_first");
                Check(iTextSharp.text.pdf.parser.PdfTextExtractor.GetTextFromPage(reader,2).Contains("page 3"),"extract_order_last");
                Check(reader.Info["Title"]=="Workspace regression","preserve_metadata");
                Check(SimpleBookmark.GetBookmark(reader).Count==2,"preserve_bookmarks");
            }
            var report=Field(Form,"_LogControl");
            if(modern) {
                Console.WriteLine("TASK_STATE="+Prop(report,"State")+" LOG="+((Control)Field(report,"_LogBox")).Text); Check(Prop(report,"State").ToString()=="Succeeded","task_success"); Capture("task");
                Call(report,"Reset"); Call(report,"SetProgress",5); Call(report,"Complete",null,true); Check(Prop(report,"State").ToString()=="Cancelled","task_cancelled");
                Call(report,"Reset"); Call(report,"Complete",new InvalidOperationException("fixture failure"),false); Check(Prop(report,"State").ToString()=="Failed","task_failed");
                Call(report,"Reset"); Call(report,"PrintMessage","fixture log error",Enum.Parse(App.GetType("PDFPatcher.Tracker+Category"),"Error")); Call(report,"Complete",null,false); Check(Prop(report,"State").ToString()=="CompletedWithErrors","task_logged_errors");
                Call(Form,"ResetWorker"); var failure=(System.ComponentModel.BackgroundWorker)Call(Form,"GetWorker"); failure.DoWork += (s,e)=>{throw new InvalidOperationException("fixture async error");}; failure.RunWorkerAsync(); WaitWorker(); Check(Prop(report,"State").ToString()=="Failed","worker_exception_is_failed");
                Call(Form,"ResetWorker"); var cancellation=(System.ComponentModel.BackgroundWorker)Call(Form,"GetWorker"); cancellation.DoWork += (s,e)=>{for(int i=0;i<100;i++){Thread.Sleep(10);if(cancellation.CancellationPending){e.Cancel=true;return;}}}; cancellation.RunWorkerAsync(); Pump(100); cancellation.CancelAsync(); Set(context,"Abort",true); WaitWorker(); Check(Prop(report,"State").ToString()=="Cancelled","worker_cancellation_is_cancelled");
                Call(Form,"ResetWorker"); var logged=(System.ComponentModel.BackgroundWorker)Call(Form,"GetWorker"); logged.DoWork += (s,e)=>{ Call(App.GetType("PDFPatcher.Tracker"),"TraceMessage",Enum.Parse(App.GetType("PDFPatcher.Tracker+Category"),"Error"),"fixture error from worker"); }; logged.ProgressChanged += (s,e)=>Console.WriteLine("WORKER_PROGRESS="+e.ProgressPercentage+":"+e.UserState); logged.RunWorkerCompleted += (s,e)=>Console.WriteLine("WORKER_END="+e.Cancelled+":"+e.Error); logged.RunWorkerAsync(); WaitWorker(); Console.WriteLine("WORKER_STATE="+Prop(report,"State")+" ERRORS="+Prop(report,"ErrorCount")+" ABORT="+Prop(context,"Abort")); Check(Prop(report,"State").ToString()=="CompletedWithErrors","worker_logged_error_is_partial");
                var nav=(Control)Field(Form,"_Navigation"); var search=(TextBox)All(nav).First(x=>x.Name=="ToolSearch"); search.Text="ExtractPages"; Pump(50); Check(All(nav).OfType<Button>().Count(x=>x.Visible && x.Text.Contains("提取页面"))==1,"tool_search"); search.Clear(); Call(nav,"SetCompact",true); Check(nav.Width==56,"compact_navigation"); Call(nav,"SetCompact",false);
                Form.Size=new Size(1024,720); Select("ExtractPages"); Pump(50); Capture("compact");
            }
            Select("FrontPage");
            Console.WriteLine("RESULT=PASS");
    }
}
