using Sledge.Common;
using UI.BspEditor.IMessageBox;
using Sledge.BspEditor.IMessageBox;
using Sledge.Common.Shell.Hooks;
using System.ComponentModel.Composition;
using System.Threading.Tasks;
using SysMessageBox = System.Windows.Forms.MessageBox;

namespace UI.BspEditor.IMessageBox
{
    [Export(typeof(IMessageBoxFactory))]
    [Export(typeof(IInitialiseHook))]
    internal class MessageBoxFactory : IMessageBoxFactory, IInitialiseHook
    {
        
        public Task<DialogResult> Create(string text, string caption, MessageBoxButtons? buttons, MessageBoxIcon? icon)
        {
            var result = SysMessageBox.Show(
                text,
                caption,
                WinFormsMessageBoxEnumConverter.ToWinForms(buttons ?? MessageBoxButtons.OK),
                WinFormsMessageBoxEnumConverter.ToWinForms(icon ?? MessageBoxIcon.None));
            return Task.FromResult((DialogResult)result);
        }

        public Task OnInitialise()
        {
            IMessageBoxFactory.Instance = this;
            return Task.CompletedTask;  
        }
    }
}
