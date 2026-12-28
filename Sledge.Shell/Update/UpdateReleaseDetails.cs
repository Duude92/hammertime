using System;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Sledge.Shell.Update
{
	public class UpdateReleaseDetails
	{
		public string Tag { get; }
		public string Name { get; }
		public string Changelog { get; }
		public string FileName { get; }
		public string DownloadUrl { get; }
		public DateTime PublishDate { get; }

		public bool Exists => Tag != null;

		public UpdateReleaseDetails(string jsonString, string tag, string arch, string ui = "winforms")
		{
			var obj = JsonConvert.DeserializeObject(jsonString) as JArray;
			if (obj == null || obj.Count < 1) return;

			var rel = obj.OfType<JObject>().FirstOrDefault(x => x.GetValue("tag_name")?.ToString().Equals(tag) == true);
			// If tag not found - download latest tag
			rel = rel ?? obj.OfType<JObject>().FirstOrDefault(x => x.GetValue("tag_name")?.ToString().Equals("latest") == true);

			var assets = rel?.GetValue("assets") as JArray;
			if (assets == null || assets.Count < 1) return;

			var exeAsset = FindExeAsset(assets, arch, ui);
			if (exeAsset == null) return;

			Tag = rel.GetValue("tag_name")?.ToString();
			Name = rel.GetValue("name")?.ToString();
			Changelog = rel.GetValue("body")?.ToString() ?? string.Empty;
			FileName = exeAsset.GetValue("name")?.ToString();
			DownloadUrl = exeAsset.GetValue("url")?.ToString();
			PublishDate = exeAsset.GetValue("created_at")?.Value<DateTime>() ?? DateTime.MinValue;
		}

		private static JObject FindExeAsset(JArray assets, string arch, string ui)
		{
			var exeAssets = assets
				.OfType<JObject>()
				.Where(o => o.GetValue("name")?.ToString().EndsWith(".exe", StringComparison.OrdinalIgnoreCase) == true)
				.ToList();

			if (exeAssets.Count == 0) return null;

			static bool HasToken(JObject asset, string token) =>
				!string.IsNullOrWhiteSpace(token) &&
				asset.GetValue("name").ToString().IndexOf($".{token}.", StringComparison.OrdinalIgnoreCase) >= 0;

			if (!string.IsNullOrWhiteSpace(ui))
			{
				// 1. Exact UI + arch match (e.g. Hammertime.Editor.avalonia.x64.<ver>.exe)
				var exact = exeAssets.FirstOrDefault(o => HasToken(o, ui) && HasToken(o, arch));
				if (exact != null) return exact;

				// 2. Exact UI match (any arch, e.g. x64-only Avalonia when saved arch setting is x86)
				var uiOnly = exeAssets.FirstOrDefault(o => HasToken(o, ui));
				if (uiOnly != null) return uiOnly;
			}

			// 3. Unqualified (legacy/WinForms) installer matching arch (e.g. Hammertime.Editor.<ver>.x64.exe)
			var unqualified = exeAssets.Where(o => !HasToken(o, "winforms") && !HasToken(o, "avalonia")).ToList();
			var legacyArch = unqualified.FirstOrDefault(o => HasToken(o, arch)) ?? unqualified.FirstOrDefault();
			if (legacyArch != null) return legacyArch;

			// 4. Fallback: any installer matching arch, then any .exe
			return exeAssets.FirstOrDefault(o => HasToken(o, arch))
				?? exeAssets.FirstOrDefault();
		}
	}
}
