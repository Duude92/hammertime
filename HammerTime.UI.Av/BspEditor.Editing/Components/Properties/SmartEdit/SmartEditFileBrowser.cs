using System;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.Shell;
using UI.Common;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Media;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using NetCoreAudio;
using UI.BspEditor.Controls.FileSystem;
using Sledge.BspEditor.Documents;
using Sledge.Common;
using Sledge.Common.Logging;
using Sledge.Common.Translations;
using Sledge.DataStructures.GameData;
using Sledge.FileSystem;
using Sledge.Shell;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    [AutoTranslate]
    public class SmartEditFileBrowser : SmartEditControl
    {
        private WeakReference<IFile> _root;

        private readonly TextBox _textBox;
        private readonly Button _browseButton;
        private readonly Button _previewButton;

        public SmartEditFileBrowser()
        {

            _textBox = new TextBox { Width = 180 };
            _textBox.TextChanged += (sender, e) => OnValueChanged();
            Children.Add(_textBox);

            _browseButton = new Button { Content = "Browse", Margin = new Thickness(1) };
            _browseButton.Click += OpenModelBrowser;
            Children.Add(_browseButton);

            _previewButton = new Button { Content = "Preview", Margin = new Thickness(1) };
            _previewButton.Click += PreviewSelection;
            Children.Add(_previewButton);

            _root = new WeakReference<IFile>(null);
        }

        public string Browse
        {
            set { this.InvokeLater(() => _browseButton.Content = value); }
        }

        public string Preview
        {
            set { this.InvokeLater(() => _previewButton.Content = value); }
        }

        public override string PriorityHint => "H";

        public override bool SupportsType(VariableType type)
        {
            return type == VariableType.Studio || type == VariableType.Sound;
        }

        private FileSystemBrowserDialog CreateDialog(IFile root)
        {
            var fs = new FileSystemBrowserDialog(root);
            switch (Property.VariableType)
            {
                case VariableType.Studio:
                    fs.Filter = "*.mdl";
                    fs.FilterText = "Models (*.mdl)";
                    break;
                case VariableType.Sprite:
                    fs.Filter = "*.spr,*.mdl";
                    fs.FilterText = "Sprites (*.spr), Models (*.mdl)";
                    break;
                case VariableType.Sound:
                    fs.Filter = "*.wav,*.mp3";
                    fs.FilterText = "Audio (*.wav, *.mp3)";
                    break;
            }
            return fs;
        }

        private async void OpenModelBrowser(object sender, EventArgs e)
        {
            if (!_root.TryGetTarget(out var rt)) return;
            var path = rt;
            var basePath = _textBox.Text;
            switch (Property.VariableType)
            {
                case VariableType.Sound:
                    path = rt.TraversePath("sound") ?? rt;
                    break;
                case VariableType.Sprite:
                    path = rt.TraversePath("sprites") ?? rt;
                    break;
                case VariableType.Studio:
                    break;
            }
            if (!String.IsNullOrEmpty(basePath))
            {
                var file = path.TraversePath(basePath);
                var directory = Path.GetDirectoryName(file?.FullPathName);
                if (!String.IsNullOrEmpty(directory))
                {
                    path = rt.TraversePath(directory) ?? path;
                }
            }

            var owner = TopLevel.GetTopLevel(this) as Window;
            var fb = CreateDialog(path);
            var result = owner != null ? await fb.ShowDialog<DialogResult>(owner) : DialogResult.None;
            if (result == DialogResult.OK && fb.SelectedFiles.Any())
            {
                var f = fb.SelectedFiles.First();
                _textBox.Text = GetPath(f);
            }
        }

        private void PreviewSelection(object sender, EventArgs e)
        {
            if (!_root.TryGetTarget(out var rt)) return;

            var path = _textBox.Text;
            if (Property.VariableType == VariableType.Sound) path = "sound/" + path;

            var file = rt.TraversePath(path);
            if (file == null || !file.Exists) return;

            switch (file.Extension?.ToLower())
            {
                case "mp3":
                case "wav":
                    PreviewAudio(file);
                    break;
            }
        }

        private void PreviewAudio(IFile audioFile)
        {
            ThreadPool.QueueUserWorkItem(_ =>
            {
                try
                {
                    var composite = audioFile as CompositeFile;
                    var player = new Player();
                    player.Play(composite.FirstFile.FullPathName);
                }
                catch (Exception e)
                {
                    Log.Error(nameof(SmartEditFileBrowser), "Exception playing audio file", e);
                }
            });
        }

        private string GetPath(IFile file)
        {
            var path = "";
            while (file != null && !(file is RootFile))
            {
                if (Property.VariableType == VariableType.Sound && file.Name.ToLower() == "sound" && (file.Parent == null || file.Parent is RootFile)) break;
                path = "/" + file.Name + path;
                file = file.Parent;
            }
            return path.TrimStart('/');
        }

        protected override string GetName()
        {
            return OriginalName;
        }

        protected override string GetValue()
        {
            return _textBox.Text;
        }

        protected override void OnSetProperty(MapDocument document)
        {
            _previewButton.IsVisible = Property.VariableType == VariableType.Sound;

            _root = new WeakReference<IFile>(document.Environment.Root);
            _textBox.Text = PropertyValue;
        }
    }
}
