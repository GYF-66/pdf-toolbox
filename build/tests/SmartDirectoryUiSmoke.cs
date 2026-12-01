using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using System.Collections.Generic;
using iTextSharp.text;
using iTextSharp.text.pdf;
class SmartDirectoryUiSmoke {
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
 static Assembly A;static Form form;static string output;
 static object Prop(object o,string p){return (o as Type??o.GetType()).GetProperty(p,F).GetValue(o is Type?null:o,null);}
 static object Field(object o,string n){return o.GetType().GetField(n,F).GetValue(o);}
 static object Call(object o,string n,params object[] a){try{return (o as Type??o.GetType()).GetMethods(F).First(m=>m.Name==n&&m.GetParameters().Length==a.Length).Invoke(o is Type?null:o,a);}catch(TargetInvocationException e){throw e.InnerException;}}
 static void Check(bool b,string n){if(!b)throw new Exception("FAIL "+n);Console.WriteLine("PASS "+n);}
 static void Pump(int ms){var end=DateTime.UtcNow.AddMilliseconds(ms);do{Application.DoEvents();Thread.Sleep(10);}while(DateTime.UtcNow<end);}
 static void Capture(string n){using(var b=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(b,new System.Drawing.Rectangle(0,0,b.Width,b.Height));b.Save(Path.Combine(output,n+".png"));}}
 static void Wait(){var end=DateTime.UtcNow.AddSeconds(45);while((bool)Prop(form,"IsWorkerBusy")){Pump(40);if(DateTime.UtcNow>end)throw new Exception("Worker timed out");}Pump(150);}
 static void TocFixture(string p){using(var f=File.Create(p))using(var d=new Document(PageSize.A4)){var w=PdfWriter.GetInstance(d,f);d.Open();for(int i=1;i<=5;i++){if(i>1)d.NewPage();if(i==1)d.Add(new Paragraph("A book for smart directory regression"));else if(i==2){d.Add(new Paragraph("Contents",FontFactory.GetFont("Helvetica",24)));for(int n=1;n<=3;n++)d.Add(new Paragraph("Chapter "+n+" Topic "+n+" ............ "+n));}else{d.Add(new Paragraph("Chapter "+(i-2)+" Topic "+(i-2),FontFactory.GetFont("Helvetica",24)));d.Add(new Paragraph("Ordinary body text for the generated book."));ColumnText.ShowTextAligned(w.DirectContent,Element.ALIGN_CENTER,new Phrase((i-2).ToString()),297,20,0);}}}}
 static int exitCode;
 [STAThread]static int Main(string[] args){try{
  Console.OutputEncoding=System.Text.Encoding.UTF8;output=Path.GetFullPath(args[0]);Directory.CreateDirectory(output);Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PDFPatcher.exe");if(!File.Exists(exe))exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pdf工具包.exe");A=Assembly.LoadFrom(exe);
  var context=A.GetType("PDFPatcher.AppContext");form=(Form)Activator.CreateInstance(A.GetType("PDFPatcher.MainForm"));context.GetProperty("MainForm",F).SetValue(null,form,null);context.GetProperty("SaveAppSettings",F).SetValue(null,false,null);
  form.Shown+=(s,e)=>form.BeginInvoke((Action)(()=>{try{RunChecks(args,context);}catch(Exception ex){Console.Error.WriteLine(ex.GetType().FullName+": "+ex.Message);exitCode=1;}finally{form.Close();}}));
  Application.Run(form);form.Dispose();return exitCode;
 }catch(Exception e){Console.Error.WriteLine(e.GetType().FullName+": "+e.Message);return 1;}}
 static void RunChecks(string[] args,Type context){
   Control.CheckForIllegalCrossThreadCalls=true;form.Size=new Size(1280,860);Console.WriteLine("ASYNC_CONTEXT="+SynchronizationContext.Current.GetType().Name);Call(A.GetType("PDFPatcher.Tracker"),"SetWorker",new object[]{null});
   var generator=A.GetType("PDFPatcher.Processor.SmartBookmarkGenerator");var toc=Path.Combine(output,"toc-source.pdf");TocFixture(toc);var tocOut=Path.Combine(output,"toc-smart.pdf");if(File.Exists(tocOut))File.Delete(tocOut);var result=Call(generator,"Generate",toc,tocOut);
   using(var r=new PdfReader(tocOut)){var marks=SimpleBookmark.GetBookmark(r);Check(marks.Count==3,"toc_three_chapters");for(int i=0;i<3;i++)Check(marks[i]["Page"].ToString().StartsWith((i+3)+" "),"toc_printed_to_pdf_offset_"+(i+1));}
   try{Call(generator,"Generate",toc,toc);throw new Exception("Accepted source overwrite");}catch(IOException){Console.WriteLine("PASS reject_source_overwrite");}
   var before=File.ReadAllBytes(tocOut);try{Call(generator,"Generate",toc,tocOut);throw new Exception("Accepted existing output");}catch(IOException){Check(before.SequenceEqual(File.ReadAllBytes(tocOut)),"reject_existing_output_without_change");}
   context.GetProperty("Abort",F).SetValue(null,true,null);var cancelled=Path.Combine(output,"cancelled.pdf");try{Call(generator,"Generate",toc,cancelled);throw new Exception("Ignored cancellation");}catch(OperationCanceledException){Check(!File.Exists(cancelled),"cancel_has_no_partial_output");}finally{context.GetProperty("Abort",F).SetValue(null,false,null);}
   Exception cancelledError=null;var during=Path.Combine(output,"cancel-during-ocr.pdf");var thread=new Thread(()=>{try{Call(generator,"Generate",Path.GetFullPath(args[2]),during);}catch(Exception ex){cancelledError=ex;}});thread.Start();Thread.Sleep(800);context.GetProperty("Abort",F).SetValue(null,true,null);Check(thread.Join(15000),"cancel_during_ocr_returns_promptly");context.GetProperty("Abort",F).SetValue(null,false,null);Check(cancelledError is OperationCanceledException&&!File.Exists(during),"cancel_during_ocr_removes_partial_pdf");
   var c=(Control)Call(form,"SelectFunctionList",Enum.Parse(A.GetType("PDFPatcher.Function"),"BookmarkGenerator"));Pump(200);var smart=(Button)Prop(c,"DefaultButton");var source=(Control)Field(c,"_SourceFileControl");var legacy=(Button)Field(c,"_ExportBookmarkButton");
   Check(smart.Name=="_SmartGenerateButton"&&smart.Visible,"smart_is_visible_default_action");Check(!legacy.Visible,"xml_hidden_by_default");Capture("smart-ready");
   string input=Path.GetFullPath(args[1]);source.Text=input;smart.PerformClick();Wait();var label=(Label)Field(c,"_SmartResultLabel");Console.WriteLine("UI_RESULT="+label.Text);Check(label.Text.Contains("输出："),"ui_one_click_has_pdf_output");Capture("smart-complete");for(Control x=(Button)Field(c,"_OpenSmartOutputButton");x!=null;x=x.Parent)Console.WriteLine("CONTROL="+x.GetType().Name+"|"+x.Name+"|enabled="+x.Enabled+"|visible="+x.Visible);Check(((Button)Field(c,"_OpenSmartOutputButton")).Enabled,"open_output_enabled");
   form.Size=new Size(1000,760);Pump(100);Capture("smart-compact");
   string first=(string)Field(c,"_lastSmartOutput");var firstBytes=File.ReadAllBytes(first);smart.PerformClick();Wait();string second=(string)Field(c,"_lastSmartOutput");Check(first!=second&&firstBytes.SequenceEqual(File.ReadAllBytes(first)),"repeat_click_uses_unique_output_and_preserves_previous");using(var r=new PdfReader(second))Check(SimpleBookmark.GetBookmark(r).Count==3,"repeat_click_does_not_duplicate_bookmarks");
   var log=Field(form,"_LogControl");log.GetType().GetMethod("Hide").Invoke(log,null);source.Text=Path.GetFullPath(args[2]);smart.PerformClick();Wait();Check(Prop(log,"State").ToString()=="CompletedWithNotice","zero_chapters_is_notice_not_success");Capture("smart-page-navigation");
   Check(!Directory.GetFiles(output,".pdf-toolbox-*.tmp").Any(),"no_temporary_pdf_left");
   Call(form,"ResetWorker");var closingWorker=(System.ComponentModel.BackgroundWorker)Call(form,"GetWorker");
   closingWorker.DoWork+=(s,e)=>{for(int i=0;i<200;i++){Thread.Sleep(10);if(closingWorker.CancellationPending){e.Cancel=true;return;}}};
   closingWorker.RunWorkerAsync();Pump(100);form.Close();Check(!form.IsDisposed&&(bool)Prop(context,"Abort"),"close_during_work_waits_for_cleanup");Wait();Check(Prop(log,"State").ToString()=="Cancelled","close_during_work_cancels_task");
   Console.WriteLine("RESULT=PASS");
 }
}
