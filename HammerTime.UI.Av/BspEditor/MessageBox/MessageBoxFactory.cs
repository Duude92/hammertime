using MsBox.Avalonia;
using UI.Common;
using UI.BspEditor.IMessageBox;
using Sledge.BspEditor.IMessageBox;
using Sledge.Common;
using Sledge.Common.Shell.Hooks;
using System.ComponentModel.Composition;
using System.Threading.Tasks;

namespace UI.BspEditor.IMessageBox
{
    [Export(typeof(IMessageBoxFactory))]
    [Export(typeof(IInitialiseHook))]
    internal class MessageBoxFactory : IMessageBoxFactory, IInitialiseHook
    {
        public async Task<DialogResult> Create(string text, string caption, MessageBoxButtons? buttons = null, MessageBoxIcon? icon = null)
        {
            var avaloniaButtons = AvaloniaMessageBoxEnumConverter.ToAvalonia(buttons ?? MessageBoxButtons.OK);
            var avaloniaIcon = AvaloniaMessageBoxEnumConverter.ToAvalonia(icon ?? MessageBoxIcon.None);
            var msg = MessageBoxManager.GetMessageBoxStandard(caption, text, avaloniaButtons, avaloniaIcon);
            var result = await msg.ShowWindowAsync();
            return result switch
            {
                MsBox.Avalonia.Enums.ButtonResult.Ok => DialogResult.OK,
                MsBox.Avalonia.Enums.ButtonResult.Yes => DialogResult.Yes,
                MsBox.Avalonia.Enums.ButtonResult.No => DialogResult.No,
                MsBox.Avalonia.Enums.ButtonResult.Abort => DialogResult.Abort,
                MsBox.Avalonia.Enums.ButtonResult.Cancel => DialogResult.Cancel,
                _ => DialogResult.None
            };
        }
        public Task OnInitialise()
        {
            IMessageBoxFactory.Instance = this;
            return Task.CompletedTask;
        }

    }
}
