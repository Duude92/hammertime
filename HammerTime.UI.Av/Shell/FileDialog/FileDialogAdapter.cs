using Avalonia;
using UI.Shell.Controls;
using UI.Common;
using UI.Shell.FileDialog;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using Sledge.Common;
using Sledge.Shell.Controls;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace UI.Shell.FileDialog
{
	internal class FileDialogAdapter : IFileDialog
	{
		private readonly bool _saveDialog;
		private string _filter;
		private int _filterIndex = 1;
		private string _fileName;
		private string _initialDirectory;
		private bool _multiselect;
        private string _title;

        public FileDialogAdapter(bool saveDialog)
		{
			_saveDialog = saveDialog;
		}

		public string Filter
		{
			get => _filter;
			set => _filter = value;
		}

		public int FilterIndex
		{
			get => _filterIndex;
			set => _filterIndex = value;
		}

		public string InitialDirectory { get => _initialDirectory; set => _initialDirectory = value; }
		public bool Multiselect { get => _multiselect; set => _multiselect = value; }

		public string FileName { get => _fileName; set => _fileName = value; }
        public string Title { get => _title; set => _title = value; }

        public async Task<DialogResult> ShowDialogAsync()
		{
			var storageProvider = GetStorageProvider();
			if (_saveDialog ? !storageProvider.CanSave : !storageProvider.CanOpen)
			{
				throw new NotSupportedException(_saveDialog
					? "The current platform does not support saving files through Avalonia's storage provider."
					: "The current platform does not support opening files through Avalonia's storage provider.");
			}

			var fileTypes = ParseFileTypes(_filter);
			IStorageItem selectedFile;

			if (_saveDialog)
			{
				var selectedTypeIndex = Math.Clamp(_filterIndex - 1, 0, Math.Max(fileTypes.Count - 1, 0));
				var selectedType = fileTypes.Count == 0 ? null : fileTypes[selectedTypeIndex];
				var saveOptions = new FilePickerSaveOptions
				{
					FileTypeChoices = fileTypes,
					DefaultExtension = GetDefaultExtension(selectedType),
					ShowOverwritePrompt = true,
                    Title = _title,
                    SuggestedFileName = _fileName
                };
				selectedFile = await storageProvider.SaveFilePickerAsync(saveOptions);
			}
			else
			{
				var selectedFiles = await storageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
				{
					FileTypeFilter = fileTypes,
					AllowMultiple = _multiselect,
                    Title = _title,
                    SuggestedFileName = _fileName
                });
				selectedFile = selectedFiles.FirstOrDefault();
			}

			if (selectedFile == null) return DialogResult.Cancel;

			_fileName = selectedFile.TryGetLocalPath();
			if (string.IsNullOrEmpty(_fileName))
			{
				throw new NotSupportedException("The selected storage item does not have a local file-system path.");
			}

			_filterIndex = FindMatchingFilterIndex(fileTypes, _fileName, _filterIndex);
			return DialogResult.OK;
		}

		private static IStorageProvider GetStorageProvider()
		{
			var lifetime = Application.Current?.ApplicationLifetime;
			var topLevel = lifetime switch
			{
				IClassicDesktopStyleApplicationLifetime desktop => desktop.MainWindow,
				ISingleViewApplicationLifetime singleView => singleView.MainView as TopLevel,
				_ => null
			};

			return topLevel?.StorageProvider
				?? throw new InvalidOperationException("The Avalonia application has no active top-level window for file picking.");
		}

		private static List<FilePickerFileType> ParseFileTypes(string filter)
		{
			var parts = (filter ?? string.Empty).Split('|');
			var fileTypes = new List<FilePickerFileType>();

			for (var i = 0; i + 1 < parts.Length; i += 2)
			{
				var patterns = parts[i + 1]
					.Split(';', StringSplitOptions.RemoveEmptyEntries)
					.Select(pattern => pattern.Trim())
					.Where(pattern => pattern.Length > 0)
					.ToArray();

				if (patterns.Length == 0) continue;
				fileTypes.Add(new FilePickerFileType(parts[i]) { Patterns = patterns });
			}

			return fileTypes;
		}

		private static string GetDefaultExtension(FilePickerFileType fileType)
		{
			var pattern = fileType?.Patterns?.FirstOrDefault(p => p.StartsWith("*.", StringComparison.Ordinal));
			return pattern == null || pattern == "*.*" ? null : pattern.Substring(2);
		}

		private static int FindMatchingFilterIndex(IReadOnlyList<FilePickerFileType> fileTypes, string fileName, int fallback)
		{
			var extension = Path.GetExtension(fileName);
			for (var i = 0; i < fileTypes.Count; i++)
			{
				if (fileTypes[i].Patterns?.Any(pattern =>
					pattern == "*.*" || pattern.StartsWith("*.", StringComparison.Ordinal) &&
					extension.Equals(pattern.Substring(1), StringComparison.OrdinalIgnoreCase)) == true)
				{
					return i + 1;
				}
			}

			return fallback;
		}
	}
}
