using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;
using iTextSharp.text;
using iTextSharp.text.pdf;
using DrawingFont = System.Drawing.Font;
class SmartColorDirectorySmoke {
 const BindingFlags F=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);}
 static IEnumerable<Dictionary<string,object>> Flat(IList<Dictionary<string,object>> marks){foreach(var m in marks){yield return m;if(m.ContainsKey("Kids"))foreach(var k in Flat((IList<Dictionary<string,object>>)m["Kids"]))yield return k;}}
 static void Fixture(string path){using(var stream=File.Create(path))using(var doc=new Document(PageSize.A4,0,0,0,0)){
  var writer=PdfWriter.GetInstance(doc,stream);doc.Open();
  for(int page=0;page<2;page++){
   if(page>0)doc.NewPage();
   using(var bitmap=new Bitmap(1200,1700,PixelFormat.Format24bppRgb))using(var g=Graphics.FromImage(bitmap))
   using(var title=new DrawingFont("Microsoft YaHei",44,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var topic=new DrawingFont("Microsoft YaHei",32,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var number=new DrawingFont("Arial",32,FontStyle.Bold,GraphicsUnit.Pixel))
   using(var body=new DrawingFont("Arial",28,FontStyle.Regular,GraphicsUnit.Pixel))
   using(var pale=new SolidBrush(Color.FromArgb(244,151,166))){
    g.Clear(Color.White);if(page==0)g.DrawString("填空题",title,pale,500,160);
    g.DrawString(page==0?"函数极限连续":"导数与微分",topic,pale,830,300);
    for(int i=0;i<2;i++){
     int y=370+i*560;g.FillRectangle(pale,155,y,115,62);
     g.DrawString((page*2+i+1).ToString(),number,Brushes.White,190,y+9);
     g.DrawString("答案",topic,pale,310,y+4);
     g.DrawString("128 + 640 = 768.  y = x + 2.",body,Brushes.Black,160,y+150);
     g.DrawString("Ordinary explanation; not a chapter title.",body,Brushes.Black,160,y+220);
    }
    using(var encoded=new MemoryStream()){bitmap.Save(encoded,ImageFormat.Png);var image=iTextSharp.text.Image.GetInstance(encoded.ToArray());image.ScaleAbsolute(595,842);image.SetAbsolutePosition(0,0);writer.DirectContent.AddImage(image);}
   }
  }
 }}
 [STAThread] static int Main(string[] args){try{
  Console.OutputEncoding=System.Text.Encoding.UTF8;Application.EnableVisualStyles();string output=Path.GetFullPath(args[0]);Directory.CreateDirectory(output);
  string exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PDFPatcher.exe");if(!File.Exists(exe))exe=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pdf工具包.exe");var a=Assembly.LoadFrom(exe);
  using(var form=(Form)Activator.CreateInstance(a.GetType("PDFPatcher.MainForm"))){
   var context=a.GetType("PDFPatcher.AppContext");context.GetProperty("MainForm",F).SetValue(null,form,null);context.GetProperty("SaveAppSettings",F).SetValue(null,false,null);
   a.GetType("PDFPatcher.Tracker").GetMethod("SetWorker",F).Invoke(null,new object[]{null});var generate=a.GetType("PDFPatcher.Processor.SmartBookmarkGenerator").GetMethod("Generate",F);
   var source=Path.Combine(output,"color-scan.pdf");Fixture(source);var before=File.ReadAllBytes(source);var target=Path.Combine(output,"color-smart.pdf");generate.Invoke(null,new object[]{source,target});
   using(var reader=new PdfReader(target)){
    var marks=SimpleBookmark.GetBookmark(reader);var flat=Flat(marks).ToArray();Check(marks[0]["Title"].ToString()=="填空题","colored_question_type");
    Check(flat.Any(m=>m["Title"].ToString()=="函数极限连续")&&flat.Any(m=>m["Title"].ToString()=="导数与微分"),"pale_topics_recovered");
    for(int i=1;i<=4;i++)Check(flat.Any(m=>m["Title"].ToString()=="第 "+i+" 题"&&m["Page"].ToString().StartsWith(((i-1)/2+1)+" ")),"question_"+i+"_correct_page");
    Check(!flat.Any(m=>m["Title"].ToString().Contains("128")||m["Title"].ToString().Contains("640")),"formula_numbers_not_bookmarks");
   }
   Check(before.SequenceEqual(File.ReadAllBytes(source)),"colored_source_unchanged");
   var old=Path.Combine(output,"old-page-navigation.pdf");using(var reader=new PdfReader(source))using(var stream=File.Create(old))using(var stamp=new PdfStamper(reader,stream)){
    stamp.Outlines=new List<Dictionary<string,object>>{new Dictionary<string,object>{{"Title","第 1 页"},{"Action","GoTo"},{"Page","1 Fit"}},new Dictionary<string,object>{{"Title","第 2 页"},{"Action","GoTo"},{"Page","2 Fit"}}};
   }
   var retried=Path.Combine(output,"retried-smart.pdf");generate.Invoke(null,new object[]{old,retried});using(var r=new PdfReader(retried))Check(Flat(SimpleBookmark.GetBookmark(r)).Any(m=>m["Title"].ToString()=="第 4 题"),"old_page_navigation_is_reanalyzed");
  }Console.WriteLine("RESULT=PASS");return 0;
 }catch(Exception e){Console.Error.WriteLine(e.InnerException??e);return 1;}}
}
