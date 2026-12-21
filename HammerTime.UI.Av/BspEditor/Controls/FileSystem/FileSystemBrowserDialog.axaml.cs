using System;
using Sledge.BspEditor.Controls;
using UI.Common;
using UI.BspEditor.Controls.FileSystem;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Sledge.Common;
using Sledge.Common.Logging;
using Sledge.FileSystem;

namespace UI.BspEditor.Controls.FileSystem
{
    public partial class FileSystemBrowserDialog : Window
    {
        public delegate void ConfirmedButtonEventHandler(object sender, IEnumerable<IFile> selection);
        public delegate void CancelButtonEventHandler(object sender);

        public event ConfirmedButtonEventHandler Confirmed;
        public event CancelButtonEventHandler Cancelled;

        protected virtual void OnConfirmed(IEnumerable<IFile> files)
        {
            Confirmed?.Invoke(this, files);
        }

        protected virtual void OnCancelled()
        {
            Cancelled?.Invoke(this);
        }

        public List<IFile> SelectedFiles { get; private set; } = new List<IFile>();
        public DialogResult DialogResult { get; private set; } = DialogResult.None;

        public string Filter
        {
            get => Browser.Filter;
            set => Browser.Filter = value;
        }

        public string FilterText
        {
            get => Browser.FilterText;
            set => Browser.FilterText = value;
        }

        public FileSystemBrowserDialog()
        {
            InitializeComponent();
        }

        public FileSystemBrowserDialog(IFile root) : this()
        {
            Browser.Cancelled += Cancel;
            Browser.Confirmed += Confirm;

            try
            {
                Browser.File = root;
            }
            catch (Exception ex)
            {
                Log.Error(nameof(FileSystemBrowserDialog), "Exception when mounting file root", ex);
            }
        }

        private void Confirm(object sender, IEnumerable<IFile> selection)
        {
            SelectedFiles = selection.ToList();
            DialogResult = DialogResult.OK;
            OnConfirmed(SelectedFiles);
            Close(DialogResult.OK);
        }

        private void Cancel(object sender)
        {
            SelectedFiles = new List<IFile>();
            DialogResult = DialogResult.Cancel;
            OnCancelled();
            Close(DialogResult.Cancel);
        }
    }
}
