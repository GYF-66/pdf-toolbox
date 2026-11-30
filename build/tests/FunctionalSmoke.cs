using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Reflection;
using System.Text;
using System.Windows.Forms;
using iTextSharp.text.pdf;
class FunctionalSmoke
{
    static Assembly A; static string Output; static Type Worker;
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static object Call(object o,string name,params object[] args) { var t=o as Type??o.GetType(); var m=t.GetMethods(Flags).First(x=>x.Name==name && x.GetParameters().Length==args.Length); try {return m.Invoke(o is Type?null:o,args);} catch(TargetInvocationException ex){throw new Exception(name,ex.InnerException);} }
    static object New(string name) {return Activator.CreateInstance(A.GetType(name));}
    static object PathValue(string path) {return Activator.CreateInstance(A.GetType("PDFPatcher.Common.FilePath"),new object[]{path});}
    static void Set(object o,string name,object value) {o.GetType().GetProperty(name,Flags).SetValue(o,value,null);}
    static void Check(bool test,string name) {if(!test)throw new Exception("FAIL "+name);Console.WriteLine("PASS "+name);}
    static string FileName(string name) {return Path.Combine(Output,name);}
    static void PdfPages(string path,int count) {using(var pdf=new PdfReader(path))Check(pdf.NumberOfPages==count,Path.GetFileName(path)+"_pages_"+count);}
    [STAThread] static int Main(string[] args) {try {
        Output=Path.GetFullPath(args[0]); Directory.CreateDirectory(Output); var source=Path.GetFullPath(args[1]);
        Application.EnableVisualStyles(); var appPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"PDFPatcher.exe"); if(!File.Exists(appPath))appPath=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pdf工具包.exe"); A=Assembly.LoadFrom(appPath); Worker=A.GetType("PDFPatcher.Processor.Worker");
        var form=(Form)New("PDFPatcher.MainForm"); var ctx=A.GetType("PDFPatcher.AppContext");ctx.GetProperty("MainForm",Flags).SetValue(null,form,null);ctx.GetProperty("SaveAppSettings",Flags).SetValue(null,false,null);
        Call(A.GetType("PDFPatcher.Tracker"),"SetWorker",new object[]{null});
        var options=New("PDFPatcher.ExtractPageOptions");Set(options,"NumberFileNames",false);Set(options,"PageRanges","3,1");
        var selected=FileName("reordered.pdf");Call(Worker,"ExtractPages",options,source,selected);PdfPages(selected,2);
        using(var r=new PdfReader(selected)) {Check(iTextSharp.text.pdf.parser.PdfTextExtractor.GetTextFromPage(r,1).Contains("page 3"),"reorder_3_then_1");}
        Set(options,"PageRanges","");Set(options,"SeparatingMode",2);Set(options,"SeparateByPage",2);
        Call(Worker,"ExtractPages",options,source,FileName("split.pdf"));var splits=Directory.GetFiles(Output,"split*.pdf");Check(splits.Length==2,"split_two_outputs");Check(splits.Select(x=>{using(var p=new PdfReader(x))return p.NumberOfPages;}).OrderBy(x=>x).SequenceEqual(new[]{1,2}),"split_2_plus_1_pages");
        var sourceType=A.GetType("PDFPatcher.Model.SourceItem");var sources=(IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(sourceType));
        var sourceItem=Call(sourceType,"Create",source);sources.Add(sourceItem);sources.Add(Call(sourceType,"Create",selected));
        Call(Worker,"MergeDocuments",sources,PathValue(FileName("merged.pdf")),null);PdfPages(FileName("merged.pdf"),5);
        var info=FileName("info.xml");Call(Worker,"ExportInfo",PathValue(source),PathValue(info));Check(File.ReadAllText(info).Contains("First section"),"export_bookmarks_and_information");
        var imported=FileName("imported.pdf");var importer=New("PDFPatcher.ImporterOptions");var patcher=New("PDFPatcher.PatcherOptions");
        Check((bool)Call(Worker,"PatchDocument",sourceItem,PathValue(imported),info,importer,patcher,true),"import_information_and_patch");PdfPages(imported,3);
        using(var r=new PdfReader(imported))Check(SimpleBookmark.GetBookmark(r).Count==2,"import_preserves_bookmarks");
        var images=New("PDFPatcher.ImageExtracterOptions");var imageDir=FileName("images");Set(images,"OutputPath",imageDir);Set(images,"AllowRedundantImages",true);Call(Worker,"ExtractImages",source,images);
        for(int page=1;page<=3;page++) {bool found=false;foreach(var image in Directory.GetFiles(imageDir,page.ToString("0000")+"*.png")){using(var b=new Bitmap(image)){var pixel=b.GetPixel(20,20);if(b.Width==120&&b.Height==60&&pixel.B>100&&pixel.R<200)found=true;}}Check(found,"extract_embedded_image_page_"+page);}
        var render=New("MuPDF.ImageRendererOptions");var rendered=FileName("rendered");Set(render,"ExtractImagePath",rendered);Set(render,"ExtractPageRange","2");Set(render,"Dpi",72f);Call(Worker,"RenderPages",source,render);var pngs=Directory.GetFiles(rendered,"*.png");Check(pngs.Length==1,"render_selected_page_to_png");using(var bmp=new Bitmap(pngs[0]))Check(bmp.Width>500 && bmp.Height>700,"render_a4_dimensions");
        var auto=New("PDFPatcher.AutoBookmarkOptions");Set(auto,"TitleThreshold",18f);Call(Worker,"CreateBookmark",source,FileName("auto.xml"),auto);Check(File.ReadAllText(FileName("auto.xml")).Contains("Fixture page"),"automatic_bookmarks_from_titles");
        var pdfType=A.GetType("PDFPatcher.Model.SourceItem+Pdf");var renameList=(IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(pdfType));renameList.Add(sourceItem);Call(Worker,"RenameFiles",renameList,FileName("renamed.pdf"),true);Check(File.Exists(source)&&File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(FileName("renamed.pdf"))),"rename_copy_preserves_original");
        using(var rgb=new Bitmap(64,32)) {using(var g=Graphics.FromImage(rgb)){g.Clear(Color.White);g.FillRectangle(Brushes.Black,8,8,32,16);}using(var mono=(Bitmap)Call(A.GetType("PDFPatcher.Processor.Imaging.BitmapHelper"),"ToBitonal",rgb)){var fiType=Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"FreeImageNET.dll")).GetType("FreeImageAPI.FreeImageBitmap");using(var fi=(IDisposable)Activator.CreateInstance(fiType,new object[]{mono})){var encoded=(byte[])Call(A.GetType("PDFPatcher.Processor.Imaging.JBig2Encoder"),"Encode",fi);var decoded=(byte[])Call(A.GetType("PDFPatcher.Processor.Imaging.JBig2Decoder"),"Decode",encoded,null);Check(encoded.Length>0&&decoded!=null&&decoded.Length>=256,"jbig2_native_encode_decode");}}}
        var update=A.GetType("PDFPatcher.Functions.ReleaseUpdate");if(update!=null) {var bytes=Encoding.UTF8.GetBytes("{\"tag_name\":\"v1.2.0\",\"html_url\":\"https://github.com/GYF-66/pdf-toolbox/releases/tag/v1.2.0\",\"body\":\"release notes\"}");var result=Call(update,"Parse",bytes);Check(result!=null,"github_release_update_parser");}
        Console.WriteLine("OCR_DEPENDENCY="+A.GetType("PDFPatcher.Processor.ModiOcr").GetProperty("ModiInstalled",Flags).GetValue(null,null));
        Console.WriteLine("RESULT=PASS");return 0;
    }catch(Exception ex){Console.Error.WriteLine(ex);return 1;}}
}
