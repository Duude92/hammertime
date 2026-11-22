using MsBox.Avalonia;
using Sledge.Common;
using Sledge.Common.Shell.Hooks;
using System.ComponentModel.Composition;
using System.Threading.Tasks;

namespace Sledge.BspEditor.IMessageBox
{
    [Export(typeof(IMessageBoxFactory))]
    [Export(typeof(IInitialiseHook))]
    internal class MessageBoxFactory : IMessageBoxFactory, IInitialiseHook
    {
        public DialogResult Create(string text, string caption, MessageBoxButtons? buttons = null, MessageBoxIcon? icon = null)
        {
            //FIXME: This needs proper mapping between the two enums, but for now this is a quick and dirty solution.
            MsBox.Avalonia.Enums.ButtonEnum mbuttons = buttons.HasValue ? (MsBox.Avalonia.Enums.ButtonEnum)buttons.Value : MsBox.Avalonia.Enums.ButtonEnum.Ok;
            var mIcon = icon.HasValue ? (MsBox.Avalonia.Enums.Icon)icon.Value : MsBox.Avalonia.Enums.Icon.None;
            var msg = MessageBoxManager.GetMessageBoxStandard(caption, text, mbuttons, mIcon);
            return (DialogResult)msg.ShowWindowAsync().GetAwaiter().GetResult();
        }
        public Task OnInitialise()
        {
            IMessageBoxFactory.Instance = this;
            return Task.CompletedTask;
        }

    }
}
