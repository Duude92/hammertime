using Sledge.Shell.Controls;
using System;
using System.ComponentModel.Composition;

namespace Sledge.Shell.FileDialog
{
    [Export("OpenFileDialogFactory", typeof(IFileDialogFactory))]
    internal class OpenFileDialogFactory : IFileDialogFactory
    {
        public IFileDialog CreateFileDialog(Action<IFileDialog> initializer = null)
        {
            var ofd = new FileDialogAdapter(saveDialog: false);
            if (initializer != null) initializer(ofd);
            return ofd;
        }
    }
    [Export("SaveFileDialogFactory", typeof(IFileDialogFactory))]
    internal class SaveFileDialogFactory : IFileDialogFactory
    {
        public IFileDialog CreateFileDialog(Action<IFileDialog> initializer = null)
        {
            var sfd = new FileDialogAdapter(saveDialog: true);
            if (initializer != null) initializer(sfd);
            return sfd;
        }
    }
}
