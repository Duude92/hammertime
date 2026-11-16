using Sledge.Shell.Controls;
using System;
using System.ComponentModel.Composition;

namespace Sledge.Shell.FileDialog
{
    [Export("OpenFileDialogFactory", typeof(IFileDialogFactory))]
    [Export(typeof(IOpenFileDialogFactory))]
    internal class OpenFileDialogFactory : IOpenFileDialogFactory
    {
        public IFileDialog CreateFileDialog(Action<IFileDialog> initializer = null)
        {
            var ofd = new FileDialogAdapter(saveDialog: false);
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
            var sfd = new FileDialogAdapter(saveDialog: true);
            if (initializer != null) initializer(sfd);
            return sfd;
        }
    }
}
