using System;
using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Context;
using Sledge.Common.Shell.Menu;
using Sledge.Common.Translations;
using Sledge.Shell.Update;

namespace Sledge.Editor.Update
{
	[AutoTranslate]
	[Export(typeof(ICommand))]
	[MenuItem("Help", "", "Update", "B")]
	[CommandID("Sledge:Editor:CheckForUpdates")]
	public class CheckForUpdates : ICommand
	{
		private readonly IUpdateService _updateService;
		private readonly Lazy<IUpdateUi> _updateUi;

		public string Name { get; set; } = "Check for updates";
		public string Details { get; set; } = "Check online for updates";

		public string NoUpdatesTitle { get; set; } = "No updates found";
		public string NoUpdatesMessage { get; set; } = "This version of Sledge is currently up-to-date.";

		public string UpdateErrorTitle { get; set; } = "Update error";
		public string UpdateErrorMessage { get; set; } = "Error downloading the update details.";

		[ImportingConstructor]
		public CheckForUpdates(
			[Import] IUpdateService updateService,
			[Import(AllowDefault = true)] Lazy<IUpdateUi> updateUi
		)
		{
			_updateService = updateService;
			_updateUi = updateUi;
		}

		public bool IsInContext(IContext context)
		{
			return true;
		}

		public async Task Invoke(IContext context, CommandParameters parameters)
		{
			var silent = parameters.Get("Silent", false);
			var ui = _updateUi?.Value;
			var result = await _updateService.CheckForUpdatesAsync(UpdateChecker.Architecture, uiFlavor: ui?.UiFlavor);

			switch (result.Status)
			{
				case UpdateCheckStatus.ApiUnavailable:
				case UpdateCheckStatus.Error:
					if (!silent)
					{
						var message = !string.IsNullOrWhiteSpace(result.ErrorMessage)
							? result.ErrorMessage
							: UpdateErrorMessage;
						ui?.ShowUpdateError(UpdateErrorTitle, message);
					}
					break;

				case UpdateCheckStatus.UpToDate:
					if (!silent)
					{
						ui?.ShowNoUpdates(NoUpdatesTitle, NoUpdatesMessage);
					}
					break;

				case UpdateCheckStatus.UpdateAvailable:
					ui?.ShowUpdateAvailable(result.Release);
					break;
			}
		}
	}
}
