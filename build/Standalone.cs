using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows.Forms;

[assembly: AssemblyTitle("pdf工具包")]
[assembly: AssemblyProduct("pdf工具包")]
[assembly: AssemblyDescription("pdf工具包便携启动包；基于 WMJordan/PDFPatcher 二次开发")]
[assembly: AssemblyVersion("1.3.2.0")]
[assembly: AssemblyFileVersion("1.3.2.0")]

internal static class Standalone
{
    static string Hash(byte[] bytes) { using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant(); }
    [STAThread] static int Main(string[] args) {
        try {
            byte[] archive; using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("toolbox.payload")) using(var memory=new MemoryStream()) {stream.CopyTo(memory);archive=memory.ToArray();}
            bool extractOnly=args.Length==2 && args[0]=="--extract-only";
            string folder=extractOnly?Path.GetFullPath(args[1]):Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"pdf-toolbox","1.3.2",Hash(archive).Substring(0,16));
            Directory.CreateDirectory(folder);
            using(var reader=new BinaryReader(new MemoryStream(archive))) {
                if(reader.ReadString()!="PDFTOOLBOX1")throw new InvalidDataException("启动包格式错误");
                int count=reader.ReadInt32(); if(count<1||count>100)throw new InvalidDataException();
                for(int i=0;i<count;i++) {
                    string name=reader.ReadString(); if(name!=Path.GetFileName(name)||name.Contains(".."))throw new InvalidDataException();
                    int size=reader.ReadInt32(); string expected=reader.ReadString(); int packed=reader.ReadInt32();
                    if(size<0||size>100000000||packed<0||packed>100000000)throw new InvalidDataException();
                    byte[] compressed=reader.ReadBytes(packed);if(compressed.Length!=packed)throw new EndOfStreamException();
                    var target=Path.Combine(folder,name);
                    if(File.Exists(target)&&Hash(File.ReadAllBytes(target))==expected)continue;
                    byte[] bytes; using(var input=new DeflateStream(new MemoryStream(compressed),CompressionMode.Decompress))using(var output=new MemoryStream()){input.CopyTo(output);bytes=output.ToArray();}
                    if(bytes.Length!=size||Hash(bytes)!=expected)throw new InvalidDataException("启动包校验失败："+name);
                    string temp=target+".tmp-"+Guid.NewGuid().ToString("N");
                    try {File.WriteAllBytes(temp,bytes);File.Copy(temp,target,true);}finally{if(File.Exists(temp))File.Delete(temp);}
                }
            }
            if(extractOnly)return 0;
            var info=new ProcessStartInfo(Path.Combine(folder,"pdf工具包.exe")) {WorkingDirectory=folder,UseShellExecute=false};
            foreach(string arg in args) info.Arguments += "\""+arg.Replace("\"","\\\"")+"\" ";
            Process.Start(info);return 0;
        }catch(Exception ex){MessageBox.Show("启动 pdf工具包时遇到问题：\n"+ex.Message,"pdf工具包",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
    }
}
