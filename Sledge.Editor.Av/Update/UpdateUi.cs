using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Threading;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using Sledge.Common.Translations;
using Sledge.Shell.Update;

namespace Sledge.Editor.Update
{
    [Export(typeof(IUpdateUi))]
    public class AvaloniaUpdateUi : IUpdateUi
    {
        public string UiFlavor => "avalonia";

        private readonly Window _shell;
        private readonly IUpdateService _updateService;
        private readonly ITranslationStringProvider _translation;

        [ImportingConstructor]
        public AvaloniaUpdateUi(
            [Import("Shell")] Window shell,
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
            Dispatcher.UIThread.Post(() =>
            {
                var form = new UpdaterForm(details, _updateService, _translation);
                form.Show(_shell);
            });
        }

        public void ShowNoUpdates(string title, string message)
        {
            Dispatcher.UIThread.Post(async () =>
            {
                var box = MessageBoxManager.GetMessageBoxStandard(
                    title,
                    message,
                    ButtonEnum.Ok,
                    MsBox.Avalonia.Enums.Icon.Info);
                await box.ShowWindowDialogAsync(_shell);
            });
        }

        public void ShowUpdateError(string title, string message)
        {
            Dispatcher.UIThread.Post(async () =>
            {
                var box = MessageBoxManager.GetMessageBoxStandard(
                    title,
                    message,
                    ButtonEnum.Ok,
                    MsBox.Avalonia.Enums.Icon.Error);
                await box.ShowWindowDialogAsync(_shell);
            });
        }

        public async Task<UpdateInstallPromptResult> PromptInstallUpdateAsync(string title, string message)
        {
            return await Dispatcher.UIThread.InvokeAsync(async () =>
            {
                var box = MessageBoxManager.GetMessageBoxStandard(
                    title,
                    message,
                    ButtonEnum.YesNoCancel,
                    MsBox.Avalonia.Enums.Icon.Question);
                var result = await box.ShowWindowDialogAsync(_shell);

                switch (result)
                {
                    case ButtonResult.Yes:
                        return UpdateInstallPromptResult.InstallNow;
                    case ButtonResult.No:
                        return UpdateInstallPromptResult.InstallOnExit;
                    default:
                        return UpdateInstallPromptResult.Cancel;
                }
            });
        }
    }
}
