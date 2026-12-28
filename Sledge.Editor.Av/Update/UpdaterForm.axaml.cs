using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LogicAndTrick.Oy;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using Sledge.Common.Platform;
using Sledge.Common.Translations;
using Sledge.Shell.Update;
using UI.Shell.Forms;

namespace Sledge.Editor.Update
{
    public partial class UpdaterForm : BaseForm
    {
        private readonly IUpdateService _updateService;
        private readonly string _downloadingLabel;
        private readonly CancellationTokenSource _tokenSource = new CancellationTokenSource();

        private readonly UpdateReleaseDetails _details;
        private readonly string _filename;
        private bool _isClosed;

        public UpdaterForm()
        {
            InitializeComponent();
        }

        public UpdaterForm(UpdateReleaseDetails details, IUpdateService updateService, ITranslationStringProvider translations)
        {
            _details = details;
            _updateService = updateService;
            _filename = _updateService.GetDownloadFilePath(details);

            InitializeComponent();

            var prefix = GetType().FullName;

            Title = translations.GetString(prefix + ".Title") ?? "Sledge Updater";
            StatusLabel.Content = translations.GetString(prefix + ".UpdateAvailable") ?? "A new version is available!";
            _downloadingLabel = translations.GetString(prefix + ".Downloading") ?? "";

            ReleaseDetails.Text = $"{_details.Name}{Environment.NewLine}{Environment.NewLine}{_details.Changelog.Replace("\r", "").Replace("\n", Environment.NewLine)}";
        }

        private void UpdaterFormFormClosing(object sender, WindowClosingEventArgs e)
        {
            _isClosed = true;
            _tokenSource.Cancel();
        }

        private async void DownloadButtonClicked(object sender, RoutedEventArgs e)
        {
            if (_updateService == null || _details == null) return;

            StartButton.IsEnabled = false;

            var progress = new Progress<UpdateDownloadProgress>(UpdateProgress);

            try
            {
                var downloadedFile = await _updateService.DownloadUpdateAsync(_details, _filename, progress, _tokenSource.Token);
                await Oy.Publish("Sledge:Editor:UpdateDownloaded", downloadedFile);
                if (!_isClosed)
                {
                    Close();
                }
            }
            catch (OperationCanceledException)
            {
                // Download cancelled by closing the dialog
            }
            catch (Exception ex)
            {
                if (!_isClosed)
                {
                    await ShowErrorAsync(ex.Message);
                    StartButton.IsEnabled = true;
                }
            }
        }

        private void UpdateProgress(UpdateDownloadProgress progress)
        {
            if (_isClosed) return;

            ProgressBar.Value = Math.Clamp(progress.ProgressPercentage, ProgressBar.Minimum, ProgressBar.Maximum);
            if (!ProgressBar.IsVisible) ProgressBar.IsVisible = true;
            StatusLabel.Content = $"{_downloadingLabel} {Path.GetFileName(_filename)}, {progress.ProgressPercentage:0}%";
        }

        private void CancelButtonClicked(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ReleaseNotesLinkClicked(object sender, RoutedEventArgs e)
        {
            if (_updateService != null)
            {
                PlatformServices.Shell.OpenUrl(_updateService.ReleaseNotesUrl);
            }
        }

        private async Task ShowErrorAsync(string message)
        {
            var box = MessageBoxManager.GetMessageBoxStandard(
                Title ?? "Update error",
                message,
                ButtonEnum.Ok,
                MsBox.Avalonia.Enums.Icon.Error);
            await box.ShowWindowDialogAsync(this);
        }
    }
}
