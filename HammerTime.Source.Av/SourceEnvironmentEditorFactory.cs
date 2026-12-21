using System.ComponentModel.Composition;
using Avalonia.Controls;
using Sledge.BspEditor.Environment;
using Sledge.Common.Translations;
using HammerTime.Source.BspEditor.Environment;
using HammerTime.Source.BspEditor.Environment.Source;

namespace HammerTime.Source.Av;

[Export(typeof(IEnvironmentEditorFactory))]
public sealed class SourceEnvironmentEditorFactory : IEnvironmentEditorFactory
{
    public string TypeName => "SourceEnvironment";
    public IEnvironmentEditor CreateEditor() => new EnvironmentEditor();

    private sealed class EnvironmentEditor : UserControl, IEnvironmentEditor, IManualTranslate
    {
        private readonly TextBox _baseDirectory = new();
        private readonly TextBox _gameDirectory = new();
        private bool _updating;
        private SourceEnvironment _environment;

        public EnvironmentEditor()
        {
            Content = new StackPanel
            {
                Spacing = 6,
                Children =
                {
                    new TextBlock { Text = "Base directory" }, _baseDirectory,
                    new TextBlock { Text = "Game directory" }, _gameDirectory
                }
            };
            _baseDirectory.TextChanged += (_, _) => UpdateEnvironment();
            _gameDirectory.TextChanged += (_, _) => UpdateEnvironment();
        }

        public event EventHandler EnvironmentChanged;
        public object Control => this;
        public IEnvironment Environment
        {
            get => _environment;
            set
            {
                _updating = true;
                _environment = (SourceEnvironment)value;
                _baseDirectory.Text = _environment.BaseDirectory;
                _gameDirectory.Text = _environment.GameDirectory;
                _updating = false;
            }
        }

        public void Translate(ITranslationStringProvider strings) { }

        private void UpdateEnvironment()
        {
            if (_updating || _environment == null) return;
            _environment.BaseDirectory = _baseDirectory.Text ?? "";
            _environment.GameDirectory = _gameDirectory.Text ?? "";
            EnvironmentChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
