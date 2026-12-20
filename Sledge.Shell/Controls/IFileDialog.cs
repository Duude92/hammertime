using Sledge.Common;
using System;
using System.Threading.Tasks;

namespace Sledge.Shell.Controls
{
    public interface IFileDialog
    {
        string Filter { get; set; }
        int FilterIndex { get; set; }
        string InitialDirectory { get; set; }
        bool Multiselect { get; set; }
        string FileName { get; set; }
        string Title { get; set; }

        Task<DialogResult> ShowDialogAsync();

    }
    public interface IFileDialogFactory
    {
        IFileDialog CreateFileDialog(Action<IFileDialog>? initializer = null);
    }
    public interface ISaveFileDialogFactory : IFileDialogFactory
    {
    }
    public interface IOpenFileDialogFactory : IFileDialogFactory
    {
    }
}
