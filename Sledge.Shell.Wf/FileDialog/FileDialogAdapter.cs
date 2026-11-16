using Sledge.Common;
using Sledge.Shell.Controls;
using System.Windows.Forms;
using System.Threading.Tasks;

namespace Sledge.Shell.FileDialog
{
    internal class FileDialogAdapter:IFileDialog
    {
        private readonly System.Windows.Forms.FileDialog _dialog;
        public FileDialogAdapter(System.Windows.Forms.FileDialog dialog)
        {
            _dialog = dialog;
        }
        public string Filter
        {
            get => _dialog.Filter;
            set => _dialog.Filter = value;
        }
        public int FilterIndex
        {
            get => _dialog.FilterIndex;
            set => _dialog.FilterIndex = value;
        }
        public string FileName
        {
            get => _dialog.FileName;
            set => _dialog.FileName = value;
        }
        public string InitialDirectory { get => _dialog.InitialDirectory; set => _dialog.InitialDirectory = value; }
        public bool Multiselect { get => (_dialog as OpenFileDialog)?.Multiselect ?? false; set => (_dialog as OpenFileDialog).Multiselect = value; }
        public string Title { get => _dialog.Title; set => _dialog.Title = value; }

        public Task<Common.DialogResult> ShowDialogAsync()
        {
            return Task.FromResult((Common.DialogResult)_dialog.ShowDialog());
        }
    }
}
