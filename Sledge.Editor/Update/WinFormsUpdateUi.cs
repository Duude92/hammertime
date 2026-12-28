using System.ComponentModel.Composition;
using System.Threading.Tasks;
using System.Windows.Forms;
using Sledge.Common.Translations;
using Sledge.Shell.Update;
using UI.Shell;

namespace Sledge.Editor.Update
{
	[Export(typeof(IUpdateUi))]
	public class WinFormsUpdateUi : IUpdateUi
	{
		public string UiFlavor => "winforms";

		private readonly Form _shell;
		private readonly IUpdateService _updateService;
		private readonly ITranslationStringProvider _translation;

		[ImportingConstructor]
		public WinFormsUpdateUi(
			[Import("Shell")] Form shell,
			[Import] IUpdateService updateService,
			[Import] ITranslationStringProvider translation
		)
		{
			_shell = shell;
			_updateService = updateService;
			_translation = translation;
		}

		public void ShowUpdateAvailable(UpdateReleaseDetails details)
		{
			_shell.InvokeLater(() =>
			{
				var form = new UpdaterForm(details, _updateService, _translation);
				form.Show(_shell);
			});
		}

		public void ShowNoUpdates(string title, string message)
		{
			_shell.InvokeLater(() =>
			{
				MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
			});
		}

		public void ShowUpdateError(string title, string message)
		{
			_shell.InvokeLater(() =>
			{
				MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
			});
		}

		public Task<UpdateInstallPromptResult> PromptInstallUpdateAsync(string title, string message)
		{
			var tcs = new TaskCompletionSource<UpdateInstallPromptResult>();

			_shell.InvokeLater(() =>
			{
				var res = MessageBox.Show(
					message,
					title,
					MessageBoxButtons.YesNoCancel,
					MessageBoxIcon.Question,
					MessageBoxDefaultButton.Button1);

				switch (res)
				{
					case DialogResult.Yes:
						tcs.TrySetResult(UpdateInstallPromptResult.InstallNow);
						break;
					case DialogResult.No:
						tcs.TrySetResult(UpdateInstallPromptResult.InstallOnExit);
						break;
					default:
						tcs.TrySetResult(UpdateInstallPromptResult.Cancel);
						break;
				}
			});

			return tcs.Task;
		}
	}
}
