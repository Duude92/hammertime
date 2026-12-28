using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using LogicAndTrick.Oy;
using Sledge.Common.Platform;
using Sledge.Common.Translations;
using Sledge.Editor.Properties;
using Sledge.Shell.Update;
using UI.Shell.Forms;

namespace Sledge.Editor.Update
{
	public partial class UpdaterForm : BaseForm
	{
		private readonly IUpdateService _updateService;
		private readonly string _downloadingLabel;
		private readonly CancellationTokenSource _tokenSource = new CancellationTokenSource();

		private UpdateReleaseDetails _details;
		private string _filename;

		public UpdaterForm(UpdateReleaseDetails details, IUpdateService updateService, ITranslationStringProvider translations)
		{
			_details = details;
			_updateService = updateService;
			_filename = _updateService.GetDownloadFilePath(details);

			InitializeComponent();
			archBox.Text = UpdateChecker.Architecture ?? (Environment.Is64BitProcess ? "x64" : "x86");

			var prefix = GetType().FullName;

			Icon = Resources.Sledge;
			Text = translations.GetString(prefix + ".Title");
			StatusLabel.Text = translations.GetString(prefix + ".UpdateAvailable");
			_downloadingLabel = translations.GetString(prefix + ".Downloading") ?? "";

			ReleaseDetails.Text = $"{_details.Name}\r\n\r\n{_details.Changelog.Replace("\r", "").Replace("\n", "\r\n")}";
		}

		private async Task UpdateDetailsAsync()
		{
			try
			{
				var updated = await _updateService.GetLatestReleaseDetailsAsync(UpdateChecker.Architecture, _tokenSource.Token);
				if (updated != null && updated.Exists)
				{
					_details = updated;
					_filename = _updateService.GetDownloadFilePath(_details);
				}
			}
			catch (OperationCanceledException)
			{
				// Form closed while refreshing release details
			}
			catch (Exception ex)
			{
				if (!IsDisposed)
				{
					MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
				}
			}
		}

		private void UpdaterFormFormClosing(object sender, FormClosingEventArgs e)
		{
			_tokenSource.Cancel();
		}

		private async void DownloadButtonClicked(object sender, EventArgs e)
		{
			StartButton.Enabled = false;
			archBox.Enabled = false;

			var progress = new Progress<UpdateDownloadProgress>(UpdateProgress);

			try
			{
				var downloadedFile = await _updateService.DownloadUpdateAsync(_details, _filename, progress, _tokenSource.Token);
				await Oy.Publish("Sledge:Editor:UpdateDownloaded", downloadedFile);
				if (!IsDisposed)
				{
					if (InvokeRequired) BeginInvoke(new Action(Close));
					else Close();
				}
			}
			catch (OperationCanceledException)
			{
				// Download cancelled by closing the dialog
			}
			catch (Exception ex)
			{
				if (!IsDisposed)
				{
					MessageBox.Show(ex.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
					StartButton.Enabled = true;
					archBox.Enabled = true;
				}
			}
		}

		private void UpdateProgress(UpdateDownloadProgress progress)
		{
			if (IsDisposed) return;

			ProgressBar.Value = Math.Clamp(progress.ProgressPercentage, ProgressBar.Minimum, ProgressBar.Maximum);
			if (!ProgressBar.Visible) ProgressBar.Visible = true;
			StatusLabel.Text = $"{_downloadingLabel} {Path.GetFileName(_filename)}, {progress.ProgressPercentage:0}%";
		}

		private void CancelButtonClicked(object sender, EventArgs e)
		{
			Close();
		}

		private void ReleaseNotesLinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
		{
			PlatformServices.Shell.OpenUrl(_updateService.ReleaseNotesUrl);
		}

		private async void archBox_SelectedIndexChanged(object sender, EventArgs e)
		{
			UpdateChecker.Architecture = archBox.Text;
			await UpdateDetailsAsync();
		}
	}
}
