using System;
using Sledge.BspEditor.Controls;
using UI.BspEditor.Controls.FileSystem;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Sledge.FileSystem;

namespace UI.BspEditor.Controls.FileSystem
{
    public sealed class FileSystemBrowserEntry
    {
        public string Name { get; }
        public IFile File { get; }
        public bool IsDirectory { get; }
        public string IconText { get; }

        public FileSystemBrowserEntry(string name, IFile file, bool isDirectory, string iconText)
        {
            Name = name;
            File = file;
            IsDirectory = isDirectory;
            IconText = iconText;
        }
    }

    public partial class FileSystemBrowserControl : UserControl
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

        private IFile _file;
        private string _filter;
        private readonly List<Regex> _regexes = new List<Regex>();
        private readonly ObservableCollection<FileSystemBrowserEntry> _entries = new ObservableCollection<FileSystemBrowserEntry>();

        public FileSystemBrowserControl()
        {
            InitializeComponent();
            FileList.ItemsSource = _entries;
        }

        public IFile File
        {
            get => _file;
            set
            {
                _file = value;
                UpdateFile();
            }
        }

        public string FilterText
        {
            get => FilterLabel.Text == "(none)" ? "" : FilterLabel.Text;
            set => FilterLabel.Text = string.IsNullOrEmpty(value) ? "(none)" : value;
        }

        public string Filter
        {
            get => _filter;
            set
            {
                _filter = value;
                _regexes.Clear();
                _regexes.AddRange((_filter ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(f => new Regex("^" + Regex.Escape(f.Trim()).Replace("\\*", ".*") + "$", RegexOptions.IgnoreCase | RegexOptions.Compiled)));
                UpdateFile();
            }
        }

        private static string GetIconText(string filePath)
        {
            var ext = (Path.GetExtension(filePath) ?? "").Trim('.').ToLowerInvariant();
            return ext switch
            {
                "mdl" => "M",
                "spr" => "S",
                "wav" or "mp3" => "♪",
                "txt" => "T",
                _ => "📄"
            };
        }

        private void UpdateFile()
        {
            _entries.Clear();
            SelectionTextbox.Text = "";
            if (File == null) return;

            LocationTextbox.Text = File.FullPathName;
            foreach (var child in File.GetChildren().OrderBy(x => x.Name.ToLowerInvariant()))
            {
                _entries.Add(new FileSystemBrowserEntry(child.Name, child, true, "📁"));
            }
            foreach (var file in File.GetFiles().Where(x => Matches(x.Name)).OrderBy(x => x.Name.ToLowerInvariant()))
            {
                _entries.Add(new FileSystemBrowserEntry(file.Name, file, false, GetIconText(file.FullPathName)));
            }
        }

        private bool Matches(string name)
        {
            return string.IsNullOrEmpty(Filter) || _regexes.Any(x => x.IsMatch(name));
        }

        private void FileListDoubleClicked(object sender, TappedEventArgs e)
        {
            if (FileList.SelectedItems == null || FileList.SelectedItems.Count != 1) return;
            if (FileList.SelectedItems[0] is not FileSystemBrowserEntry entry) return;

            if (entry.IsDirectory)
            {
                File = File?.GetChild(entry.Name) ?? entry.File;
            }
            else
            {
                OnConfirmed(FileList.SelectedItems.OfType<FileSystemBrowserEntry>().Where(x => !x.IsDirectory).Select(x => x.File));
            }
        }

        private void UpdateSelection(object sender, SelectionChangedEventArgs e)
        {
            if (FileList.SelectedItems == null)
            {
                SelectionTextbox.Text = "";
                return;
            }
            SelectionTextbox.Text = string.Join("; ", FileList.SelectedItems.OfType<FileSystemBrowserEntry>().Select(x => x.Name));
        }

        private void UpButtonClicked(object sender, RoutedEventArgs e)
        {
            var parent = File?.Parent;
            if (parent != null) File = parent;
        }

        private void CancelButtonClicked(object sender, RoutedEventArgs e)
        {
            OnCancelled();
        }

        private void OkButtonClicked(object sender, RoutedEventArgs e)
        {
            var selected = FileList.SelectedItems?.OfType<FileSystemBrowserEntry>().Where(x => !x.IsDirectory).Select(x => x.File) ?? Enumerable.Empty<IFile>();
            OnConfirmed(selected);
        }
    }
}
