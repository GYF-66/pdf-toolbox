using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Xml;
using iTextSharp.text.pdf;
class SmartDirectorySmoke {
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
 static Assembly A;
 static object Call(Type t,string n,params object[] a){try{return t.GetMethods(F).First(m=>m.Name==n&&m.GetParameters().Length==a.Length).Invoke(null,a);}catch(TargetInvocationException e){throw e.InnerException;}}
 static string Hash(string p){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(p))).Replace("-","");}
 static void Outline(XmlWriter w,System.Collections.Generic.IList<System.Collections.Generic.Dictionary<string,object>> marks){foreach(var mark in marks){w.WriteStartElement("bookmark");w.WriteAttributeString("title",mark["Title"].ToString());w.WriteAttributeString("page",mark["Page"].ToString());if(mark.ContainsKey("Kids"))Outline(w,(System.Collections.Generic.IList<System.Collections.Generic.Dictionary<string,object>>)mark["Kids"]);w.WriteEndElement();}}
 [STAThread] static int Main(string[] args){try{
  Console.OutputEncoding=System.Text.Encoding.UTF8;var output=Path.GetFullPath(args[0]);Directory.CreateDirectory(output);var source=Path.GetFullPath(args[1]);var before=Hash(source);
  var exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PDFPatcher.exe");if(!File.Exists(exe))exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pdf工具包.exe");A=Assembly.LoadFrom(exe);
  Application.EnableVisualStyles();using(var form=(Form)Activator.CreateInstance(A.GetType("PDFPatcher.MainForm"))){
   var context=A.GetType("PDFPatcher.AppContext");context.GetProperty("MainForm",F).SetValue(null,form,null);context.GetProperty("SaveAppSettings",F).SetValue(null,false,null);Call(A.GetType("PDFPatcher.Tracker"),"SetWorker",new object[]{null});
   if(args.Length>2&&args[2]=="render"){var o=Activator.CreateInstance(A.GetType("MuPDF.ImageRendererOptions"));o.GetType().GetProperty("ExtractImagePath").SetValue(o,output,null);o.GetType().GetProperty("ExtractPageRange").SetValue(o,args.Length>3?args[3]:"1-3",null);o.GetType().GetProperty("Dpi").SetValue(o,150f,null);Call(A.GetType("PDFPatcher.Processor.Worker"),"RenderPages",source,o);Console.WriteLine("RENDERED="+output);return 0;}
   var t=A.GetType("PDFPatcher.Processor.SmartBookmarkGenerator");
   if(t==null){var xml=Path.Combine(output,"legacy.xml");Call(A.GetType("PDFPatcher.Processor.Worker"),"CreateBookmark",source,xml,Activator.CreateInstance(A.GetType("PDFPatcher.AutoBookmarkOptions")));var x=new XmlDocument();x.Load(xml);Console.WriteLine("MODE=LEGACY_XML_ONLY");Console.WriteLine("BOOKMARK_COUNT="+x.SelectNodes("/*/文档书签//书签").Count);Console.WriteLine("PDF_CREATED=False");}
   else {var target=Path.Combine(output,"smart.pdf");if(File.Exists(target))File.Delete(target);var result=Call(t,"Generate",source,target);Console.WriteLine("MODE=SMART_ONE_CLICK");foreach(var p in result.GetType().GetProperties())Console.WriteLine(p.Name+"="+p.GetValue(result,null));using(var a=new PdfReader(source))using(var b=new PdfReader(target)){if(a.NumberOfPages!=b.NumberOfPages)throw new Exception("Page count changed");for(int i=1;i<=a.NumberOfPages;i++)if(!a.GetPageContent(i).SequenceEqual(b.GetPageContent(i)))throw new Exception("Page content changed: "+i);var marks=SimpleBookmark.GetBookmark(b);if(marks==null||marks.Count==0)throw new Exception("No bookmarks");Console.WriteLine("PDF_CREATED=True");Console.WriteLine("TOP_LEVEL_BOOKMARKS="+marks.Count);foreach(var mark in marks.Take(12))Console.WriteLine("BOOKMARK="+mark["Title"]+"|"+mark["Page"]);Console.WriteLine("PRESERVED_PAGES="+b.NumberOfPages);}}
   var produced=Path.Combine(output,"smart.pdf");if(File.Exists(produced))using(var pdf=new PdfReader(produced))using(var w=XmlWriter.Create(Path.Combine(output,"outline.xml"),new XmlWriterSettings{Indent=true,Encoding=new System.Text.UTF8Encoding(false)})){w.WriteStartElement("outline");Outline(w,SimpleBookmark.GetBookmark(pdf));w.WriteEndElement();}
   if(before!=Hash(source))throw new Exception("Source bytes changed");Console.WriteLine("SOURCE_SHA256="+before);Console.WriteLine("SOURCE_UNCHANGED=True");
  }Console.WriteLine("RESULT=PASS");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
