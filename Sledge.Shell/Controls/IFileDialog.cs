using Sledge.Common;
using System;

namespace Sledge.Shell.Controls
{
    public interface IFileDialog
    {
        string Filter { get; set; }
        int FilterIndex { get; set; }
        string FileName { get; }
        DialogResult ShowDialog();

    }
    public interface IFileDialogFactory
    {
        IFileDialog CreateFileDialog(Action<IFileDialog>? initializer = null);
    }
}
