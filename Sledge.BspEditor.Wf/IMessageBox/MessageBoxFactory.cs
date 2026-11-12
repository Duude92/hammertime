using Sledge.Common;
using Sledge.Common.Shell.Hooks;
using System.ComponentModel.Composition;
using System.Threading.Tasks;
using SysMessageBox = System.Windows.Forms.MessageBox;

namespace Sledge.BspEditor.IMessageBox
{
    [Export(typeof(IMessageBoxFactory))]
    [Export(typeof(IInitialiseHook))]
    internal class MessageBoxFactory : IMessageBoxFactory, IInitialiseHook
    {
        
        public DialogResult Create(string text, string caption, MessageBoxButtons? buttons, MessageBoxIcon? icon)
        {
            // TODO: proper convertion of enums
            return (DialogResult)SysMessageBox.Show(text, caption, (System.Windows.Forms.MessageBoxButtons)buttons, (System.Windows.Forms.MessageBoxIcon)icon);
        }

        public Task OnInitialise()
        {
            IMessageBoxFactory.Instance = this;
            return Task.CompletedTask;  
        }
    }
}
