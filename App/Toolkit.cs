using System.Windows.Forms;

using System;

namespace PDFPatcher
{
	/// <summary>
	/// 支持自定义工具栏。
	/// </summary>
	sealed class Toolkit
	{
		internal static readonly Toolkit[] Toolkits = {
			new Toolkit ("编辑器","Editor","Editor","创建或修改 PDF 文档的书签，修改 PDF 文档的设置", true),
			new Toolkit ("批量修改文档","Patcher","DocumentProcessor","根据配置批量处理 PDF 文档，生成新的文档", true),
			new Toolkit ("合并文档","Merger","Merger","将多个图片和 PDF 文档合并为新的 PDF 文档", true),
			new Toolkit ("识别文本","Ocr","Ocr","识别扫描 PDF 文档的文字（需微软 Office 2003或2007的光学字符识别（OCR）引擎支持）"),
			new Toolkit ("智能生成目录","BookmarkGenerator","AutoBookmark","文字版和扫描版自动识别，一键写入目录并另存 PDF"),
			new Toolkit ("批量重命名","Rename","Rename","根据 PDF 的文本属性更改文件名", false, false),
			new Toolkit ("提取页面或拆分文档","ExtractPages","ExtractPages","提取 PDF 文档的页面或重排页面"),
			new Toolkit ("提取图片","ExtractImages","ExtractImage","无损提取 PDF 文档中的图片", true),
			new Toolkit ("转换页面为图片","RenderPages","RenderDocument","将 PDF 文档的页面转换为图片"),
			new Toolkit ("结构探查器","Inspector","DocumentInspector","探查 PDF 文档的内部结构", false, false),
			new Toolkit ("导出导入信息文件","InfoExchanger","ExportInfoFile","导出书签、文档元数据、阅读器设定等信息到信息文件"),
			new Toolkit ("程序配置","Options","AppOptions","修改 pdf工具包的程序配置", false, false)
		};
		internal static Toolkit Get(string id) {
			foreach (var item in Toolkits) {
				if (item.Identifier == id) {
					return item;
				}
			}
			return null;
		}

		public string Identifier { get; }
		public string Icon { get; }
		public string Name { get; }
		public string Description { get; }
		public bool ShowText { get; }
		public bool DefaultVisible { get; }

		internal string Group => Identifier == "Options" ? "设置" : Identifier == "Inspector" || Identifier == "InfoExchanger" ? "进阶工具" : Identifier == "ExtractPages" || Identifier == "ExtractImages" || Identifier == "RenderPages" ? "提取文档内容" : "处理 PDF 文档";
		internal string ShortDescription {
			get {
				switch (Identifier) {
					case "Editor": return "阅读 PDF，编辑书签、目录与文档属性";
					case "Patcher": return "把同一组修改应用到多个 PDF，保留可复用配置";
					case "Merger": return "将 PDF 和图片按指定顺序合并为新文档";
					case "Ocr": return "识别扫描页面文字，导出文本或写入 PDF";
					case "BookmarkGenerator": return "自动识别文字与扫描页面，直接生成带目录的 PDF";
					case "Rename": return "用文档标题、作者等属性批量命名文件";
					case "ExtractPages": return "提取指定页面，或按书签、页数拆分 PDF";
					case "ExtractImages": return "提取 PDF 内嵌原图，保留图片原始内容";
					case "RenderPages": return "将完整页面导出为 PNG、JPEG 或 TIFF 图片";
					case "Inspector": return "查看与编辑 PDF 内部对象、字典和数据流";
					case "InfoExchanger": return "导入或导出书签、元数据和阅读器设置";
					default: return Description;
				}
			}
		}
		internal string ActionText {
			get {
				switch (Identifier) {
					case "Patcher": return "开始批量处理(&S)";
					case "Merger": return "合并并保存(&S)";
					case "Ocr": return "识别并导出文本(&S)";
					case "BookmarkGenerator": return "智能生成目录(&S)";
					case "Rename": return "执行重命名(&S)";
					case "ExtractPages": return "提取或拆分 PDF(&S)";
					case "ExtractImages": return "提取原始图片(&S)";
					case "RenderPages": return "导出页面图片(&S)";
					case "InfoExchanger": return "导入信息并生成 PDF(&S)";
					default: return "执行(&S)";
				}
			}
		}
		internal bool Matches(string query) => String.IsNullOrWhiteSpace(query) || (Name + " " + ShortDescription + " " + Identifier).IndexOf(query.Trim(), StringComparison.CurrentCultureIgnoreCase) >= 0;
		internal static Toolkit ForControl(string type) {
			switch (type) {
				case "PatcherControl": return Get("Patcher");
				case "MergerControl": return Get("Merger");
				case "ExtractPageControl": return Get("ExtractPages");
				case "ExtractImageControl": return Get("ExtractImages");
				case "RenderImageControl": return Get("RenderPages");
				case "AutoBookmarkControl": return Get("BookmarkGenerator");
				case "OcrControl": return Get("Ocr");
				case "RenameControl": return Get("Rename");
				case "InfoExchangerControl": return Get("InfoExchanger");
				default: return null;
			}
		}

		private Toolkit(string name, string id, string icon, string description)
			: this(name, id, icon, description, false, true) {
		}
		private Toolkit(string name, string id, string icon, string description, bool showText)
			: this(name, id, icon, description, showText, true) {
		}
		private Toolkit(string name, string id, string icon, string description, bool showText, bool defaultVisible) {
			Name = name;
			Identifier = id;
			Icon = icon;
			Description = description;
			ShowText = showText;
			DefaultVisible = defaultVisible;
		}

		internal ToolStripButton CreateButton() {
			return new ToolStripButton(Name, Properties.Resources.ResourceManager.GetObject(Icon) as System.Drawing.Image) {
				Name = Identifier,
				Tag = Identifier,
				ToolTipText = Description,
				DisplayStyle = ShowText ? ToolStripItemDisplayStyle.ImageAndText : ToolStripItemDisplayStyle.Image
			};
		}

	}

}
