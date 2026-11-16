using Sledge.Shell.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sledge.Shell.FileDialog
{
    [Export("OpenFileDialogFactory", typeof(IFileDialogFactory))]
    [Export(typeof(IOpenFileDialogFactory))]
    internal class OpenFileDialogFactory : IOpenFileDialogFactory
    {
        public IFileDialog CreateFileDialog(Action<IFileDialog> initializer = null)
        {
            var dialog = new OpenFileDialog();
            var ofd = new FileDialogAdapter(dialog);
            if (initializer != null) initializer(ofd);
            return ofd;
        }
    }
    [Export("SaveFileDialogFactory", typeof(IFileDialogFactory))]
    [Export(typeof(ISaveFileDialogFactory))]
    internal class SaveFileDialogFactory : ISaveFileDialogFactory
    {
        public IFileDialog CreateFileDialog(Action<IFileDialog> initializer = null)
        {
            var dialog = new SaveFileDialog();
            var sfd = new FileDialogAdapter(dialog);
            if (initializer != null) initializer(sfd);
            return sfd;
        }
    }
}
