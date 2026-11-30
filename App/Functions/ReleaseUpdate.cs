using System;
using System.Collections.Generic;
using System.Net;
using System.Text;
using PowerJson;

namespace PDFPatcher.Functions
{
	internal sealed class ReleaseUpdate
	{
		internal Version Version { get; private set; }
		internal string Url { get; private set; }
		internal string Notes { get; private set; }
		internal static WebClient CreateClient() {
			ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
			var client = new WebClient(); client.Headers[HttpRequestHeader.UserAgent] = "pdf-toolbox/1.2";
			client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json"; return client;
		}
		internal static ReleaseUpdate Parse(byte[] bytes) {
			var data = Json.ToObject<Dictionary<string, object>>(Encoding.UTF8.GetString(bytes));
			object tag, url, notes; Version version;
			if (data == null || !data.TryGetValue("tag_name", out tag) || !(tag is string) || !System.Version.TryParse(((string)tag).TrimStart('v', 'V'), out version)) throw new FormatException("发布版本号格式错误");
			if (!data.TryGetValue("html_url", out url) || !(url is string) || !((string)url).StartsWith(Constants.AppRepository + "/releases/", StringComparison.OrdinalIgnoreCase)) throw new FormatException("发布地址格式错误");
			data.TryGetValue("body", out notes);
			return new ReleaseUpdate { Version = version, Url = (string)url, Notes = notes as string ?? String.Empty };
		}
	}
}
