using Sledge.Common;
using Sledge.Common.Platform;
using Sledge.Common.Shell.Settings;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;

namespace Sledge.BspEditor.Tools.Plugins
{
	[Export(typeof(ISettingsContainer))]
	public class Plugins : ISettingsContainer
	{
		public string Name => "Sledge.BspEditor.Tools.Plugins";

		public bool ValuesLoaded => true;
		[Setting("IncludeDecompilerTool")]
		private bool _includeDecompiler = false;
		private bool _shouldUpdatePlugin = false;
		[ImportingConstructor]
		public Plugins(
		[Import("Shell")]Lazy<IApp> _app
			)
		{
			_app.Value.ApplicationExit += (handle, args) =>
			{
				if (!_shouldUpdatePlugin) return;

				var files = Directory.GetFiles("./plugins/decompiler/");
				if (_includeDecompiler)
				{
					PlatformServices.Shell.SchedulePostExitFileCopy("./plugins/decompiler", ".");
				}
				else
				{
					PlatformServices.Shell.SchedulePostExitFileDelete(files.Select(Path.GetFileName), delaySeconds: 2);
				}
			};
		}

		public IEnumerable<SettingKey> GetKeys()
		{
			yield return new SettingKey("Tools/Plugins", "IncludeDecompilerTool", typeof(bool));
		}

		public void LoadValues(ISettingsStore store)
		{
			_includeDecompiler = store.Get("IncludeDecompilerTool", false);
		}

		public void StoreValues(ISettingsStore store)
		{
			var previousState = store.Get("IncludeDecompilerTool", false);
			store.Set("IncludeDecompilerTool", _includeDecompiler);
			_shouldUpdatePlugin = File.Exists("./HammerTime.Decompiler.dll") ? !_includeDecompiler : _includeDecompiler;

		}

	}
}
