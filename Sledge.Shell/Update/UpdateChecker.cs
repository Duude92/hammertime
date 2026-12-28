using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Threading.Tasks;
using LogicAndTrick.Oy;
using Sledge.Common.Scheduling;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Hooks;
using Sledge.Common.Shell.Settings;
using Sledge.Common.Translations;
using Sledge.Shell.Update;

namespace Sledge.Editor.Update
{
	[Export(typeof(IInitialiseHook))]
	[Export(typeof(IShutdownHook))]
	[Export(typeof(ISettingsContainer))]
	[AutoTranslate]
	public class UpdateChecker : IInitialiseHook, IShutdownHook, ISettingsContainer
	{
		private readonly IUpdateService _updateService;
		private readonly Lazy<IUpdateUi> _updateUi;

		private string _updateFileToInstall;

		[Setting("CheckForUpdates")] private bool _checkForUpdates = true;
		[Setting("Architecture")] private string _architecture = Environment.Is64BitProcess ? "x64" : "x86";

		public static string Architecture
		{
			get => _instance?._architecture ?? (Environment.Is64BitProcess ? "x64" : "x86");
			set
			{
				if (_instance != null)
				{
					_instance._architecture = value;
				}
			}
		}

		private static UpdateChecker _instance;

		public string UpdateDownloadedTitle { get; set; } = "Update is ready to apply";
		public string UpdateDownloadedMessage { get; set; } = "New version is downloaded succesfully.\nDo you want to restart and update now?";

		[ImportingConstructor]
		public UpdateChecker(
			[Import] IUpdateService updateService,
			[Import(AllowDefault = true)] Lazy<IUpdateUi> updateUi
		)
		{
			_updateService = updateService;
			_updateUi = updateUi;
			_instance = this;
		}

		public Task OnInitialise()
		{
#if DEBUG
			_checkForUpdates = false;
#endif
			Scheduler.Schedule(this, CheckForUpdates, TimeSpan.FromSeconds(5));

			Oy.Subscribe<string>("Sledge:Editor:UpdateDownloaded", OnUpdateDownloaded);

			return Task.CompletedTask;
		}

		public Task OnShutdown()
		{
			var fileToInstall = _updateFileToInstall;
			_updateFileToInstall = null;

			if (!string.IsNullOrWhiteSpace(fileToInstall))
			{
				_updateService.LaunchInstaller(fileToInstall);
			}

			return Task.CompletedTask;
		}

		private async Task OnUpdateDownloaded(string file)
		{
			if (string.IsNullOrWhiteSpace(file) || !File.Exists(file)) return;

			var ui = _updateUi?.Value;
			if (ui == null) return;

			var title = string.IsNullOrWhiteSpace(UpdateDownloadedTitle) ? "Update is ready to apply" : UpdateDownloadedTitle;
			var message = string.IsNullOrWhiteSpace(UpdateDownloadedMessage)
				? "New version is downloaded succesfully.\nDo you want to restart and update now?"
				: UpdateDownloadedMessage;

			var result = await ui.PromptInstallUpdateAsync(title, message);
			if (result == UpdateInstallPromptResult.Cancel) return;

			_updateFileToInstall = file;

			if (result == UpdateInstallPromptResult.InstallNow)
			{
				await Oy.Publish("Command:Run", new CommandMessage("File:Exit"));
			}
		}

		private void CheckForUpdates()
		{
			if (_checkForUpdates)
			{
				Oy.Publish("Command:Run", new CommandMessage("Sledge:Editor:CheckForUpdates", new { Silent = true }));
			}
		}

		public string Name => "Sledge.Editor.UpdateChecker";
		public bool ValuesLoaded { get; private set; } = false;

		public IEnumerable<SettingKey> GetKeys()
		{
			yield return new SettingKey("Interface", "CheckForUpdates", typeof(bool));
		}

		public void LoadValues(ISettingsStore store)
		{
			store.LoadInstance(this);
			ValuesLoaded = true;
		}

		public void StoreValues(ISettingsStore store)
		{
			store.StoreInstance(this);
		}
	}
}
