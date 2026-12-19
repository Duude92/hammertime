using Avalonia;
using Sledge.BspEditor.Editing;
using UI.Common;
using UI.BspEditor.Editing.Components.Compile;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using Sledge.BspEditor.Compile;
using Sledge.BspEditor.Editing.Components.Compile.Profiles;
using Sledge.BspEditor.Editing.Components.Compile.Specification;
using Sledge.BspEditor.Editing.DialogApi;
using Sledge.Common;
using Sledge.Common.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace UI.BspEditor.Editing.Components.Compile;

public partial class CompileDialog : Window, ICompileDialog
{
    private readonly CompileSpecification _specification;
    private readonly BuildProfileRegister _buildProfileRegister;
    private readonly List<ToolEditor> _editors = new();
    private readonly List<ProfileChoice> _choices = new();
    private CompilePreset _preset;
    private BuildProfile _profile;
    private bool _isUpdatingProfile;

    public CompileDialog(CompileSpecification specification, BuildProfileRegister buildProfileRegister)
    {
        _specification = specification;
        _buildProfileRegister = buildProfileRegister;
        InitializeComponent();
        Title = specification.Name;
        PopulatePresets();
        PopulateTools();
        PopulateProfiles();
    }

    public IEnumerable<BatchArgument> SelectedBatchArguments
    {
        get
        {
            var result = new List<BatchArgument>();
            if (_preset != null)
            {
                foreach (var tool in _specification.Tools.Where(x => _preset.ShouldRunTool(x.Name)))
                    result.Add(new BatchArgument { Name = tool.Name, Arguments = _preset.GetArguments(tool.Name) });
                return result;
            }

            if (_profile != null)
                return MakeBatchArguments(_profile.Arguments, _profile.Arguments.Keys);

            var args = _editors.ToDictionary(x => x.Tool.Name, x => x.Arguments, StringComparer.InvariantCultureIgnoreCase);
            var shouldRun = _editors.Where(x => x.Tool.Name.Equals("Shared", StringComparison.InvariantCultureIgnoreCase) || x.ShouldRun)
                .Select(x => x.Tool.Name);
            return MakeBatchArguments(args, shouldRun);
        }
    }

    public Task<DialogResult> ShowDialogAsync()
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner == null) throw new InvalidOperationException("The Avalonia application has no main window to own the compile dialog.");
        return ShowDialog<DialogResult>(owner);
    }

    DialogResult IForm.ShowDialog()
    {
        Show();
        return DialogResult.None;
    }

    bool IControl.InvokeRequired => !Dispatcher.UIThread.CheckAccess();
    bool IControl.IsHandleCreated => IsLoaded;
    object IControl.Invoke(Delegate method) => ((IControl)this).InvokeRequired
        ? InvokeOnUiThread(method).GetAwaiter().GetResult()
        : method.DynamicInvoke();
    object IControl.EndInvoke(IAsyncResult result) => ((Task<object>)result).GetAwaiter().GetResult();
    IAsyncResult IControl.BeginInvoke(Delegate method) => InvokeOnUiThread(method);

    private static async Task<object> InvokeOnUiThread(Delegate method)
    {
        return await Dispatcher.UIThread.InvokeAsync(() => method.DynamicInvoke());
    }

    private IEnumerable<BatchArgument> MakeBatchArguments(IDictionary<string, string> values, IEnumerable<string> selectedTools)
    {
        var selected = new HashSet<string>(selectedTools, StringComparer.InvariantCultureIgnoreCase);
        var shared = values.TryGetValue("Shared", out var sharedArgs) ? " " + sharedArgs : string.Empty;
        foreach (var pair in values)
        {
            if (!selected.Contains(pair.Key)) continue;
            var arguments = pair.Value + ((!pair.Key.Equals("PreTool", StringComparison.InvariantCultureIgnoreCase)
                                           && !pair.Key.Equals("PostTool", StringComparison.InvariantCultureIgnoreCase)) ? shared : string.Empty);
            yield return new BatchArgument { Name = pair.Key, Arguments = arguments };
        }
    }

    private void PopulatePresets()
    {
        foreach (var preset in _specification.Presets)
        {
            var button = new Button { HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(8) };
            button.Content = new StackPanel
            {
                Spacing = 3,
                Children =
                {
                    new TextBlock { Text = preset.Name, FontWeight = global::Avalonia.Media.FontWeight.Bold },
                    new TextBlock { Text = preset.Description, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap }
                }
            };
            button.Click += (_, _) => UsePreset(preset);
            PresetPanel.Children.Add(button);
        }

        foreach (var profile in _buildProfileRegister.GetProfiles(_specification.Name))
        {
            var button = new Button { Content = profile.Name, HorizontalAlignment = HorizontalAlignment.Stretch };
            button.Click += (_, _) => UseProfile(profile);
            PresetPanel.Children.Add(button);
        }
    }

    private void PopulateTools()
    {
        foreach (var tool in _specification.Tools.OrderBy(x => x.Order))
        {
            var editor = new ToolEditor(tool);
            _editors.Add(editor);
            if (!tool.Name.Equals("Shared", StringComparison.InvariantCultureIgnoreCase))
            {
                StepsPanel.Children.Add(new CheckBox { Content = tool.Name, IsChecked = tool.Enabled, Tag = editor });
            }

            ToolTabs.Items.Add(new TabItem { Header = tool.Name, Content = editor.Content });
        }
    }

    private void PopulateProfiles()
    {
        _choices.Clear();
        _choices.AddRange(_buildProfileRegister.GetProfiles(_specification.Name).Select(x => new ProfileChoice(x)));
        _choices.AddRange(_specification.Presets.Select(x => new ProfileChoice(x)));
        ProfileCombo.ItemsSource = _choices;
        if (_choices.Count > 0) ProfileCombo.SelectedIndex = 0;
    }

    private void ProfileSelected(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingProfile || ProfileCombo.SelectedItem is not ProfileChoice choice) return;
        _profile = choice.Profile;
        _preset = choice.Preset;
        RenameButton.IsEnabled = DeleteButton.IsEnabled = SaveProfileButton.IsEnabled = _profile != null;
        if (_profile != null) ApplyArguments(_profile.Arguments);
        else if (_preset != null) ApplyArguments(_specification.Tools.ToDictionary(x => x.Name, x => _preset.GetArguments(x.Name), StringComparer.InvariantCultureIgnoreCase));
    }

    private void ApplyArguments(IDictionary<string, string> values)
    {
        foreach (var editor in _editors)
            editor.SetArguments(values.TryGetValue(editor.Tool.Name, out var args) ? args : string.Empty);
        foreach (var item in StepsPanel.Children.OfType<CheckBox>())
        {
            var editor = (ToolEditor)item.Tag;
            item.IsChecked = values.ContainsKey(editor.Tool.Name);
        }
    }

    private void UsePreset(CompilePreset preset)
    {
        _preset = preset;
        _profile = null;
        Close(DialogResult.OK);
    }

    private void UseProfile(BuildProfile profile)
    {
        _profile = profile;
        _preset = null;
        Close(DialogResult.OK);
    }

    private void Compile(object sender, RoutedEventArgs e)
    {
        _preset = null;
        _profile = null;
        Close(DialogResult.OK);
    }

    private void Cancel(object sender, RoutedEventArgs e) => Close(DialogResult.Cancel);
    private void SwitchToAdvanced(object sender, RoutedEventArgs e) { SimplePanel.IsVisible = false; AdvancedPanel.IsVisible = true; }
    private void SwitchToSimple(object sender, RoutedEventArgs e) { AdvancedPanel.IsVisible = false; SimplePanel.IsVisible = true; }

    private void SaveProfile(object sender, RoutedEventArgs e)
    {
        if (_profile == null) return;
        _profile.Name = string.IsNullOrWhiteSpace(ProfileNameBox.Text) ? _profile.Name : ProfileNameBox.Text.Trim();
        StoreCurrentArguments(_profile);
        RefreshProfiles(_profile);
    }

    private void SaveProfileAs(object sender, RoutedEventArgs e)
    {
        var name = ProfileNameBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(name)) return;
        var profile = new BuildProfile { Name = name, SpecificationName = _specification.Name };
        StoreCurrentArguments(profile);
        _buildProfileRegister.Add(profile);
        _profile = profile;
        _preset = null;
        RefreshProfiles(profile);
    }

    private void RenameProfile(object sender, RoutedEventArgs e)
    {
        if (_profile == null || string.IsNullOrWhiteSpace(ProfileNameBox.Text)) return;
        _profile.Name = ProfileNameBox.Text.Trim();
        RefreshProfiles(_profile);
    }

    private void DeleteProfile(object sender, RoutedEventArgs e)
    {
        if (_profile == null) return;
        _buildProfileRegister.Remove(_profile);
        _profile = null;
        PopulateProfiles();
    }

    private void StoreCurrentArguments(BuildProfile profile)
    {
        var selected = new HashSet<string>(StepsPanel.Children.OfType<CheckBox>()
            .Where(x => x.IsChecked == true).Select(x => ((ToolEditor)x.Tag).Tool.Name), StringComparer.InvariantCultureIgnoreCase)
        { "Shared" };
        profile.Arguments.Clear();
        foreach (var editor in _editors)
            if (selected.Contains(editor.Tool.Name)) profile.Arguments[editor.Tool.Name] = editor.Arguments;
    }

    private void RefreshProfiles(BuildProfile selected)
    {
        _isUpdatingProfile = true;
        try
        {
            PopulateProfiles();
            ProfileCombo.SelectedItem = _choices.FirstOrDefault(x => x.Profile == selected);
            ProfileNameBox.Text = selected.Name;
        }
        finally { _isUpdatingProfile = false; }
    }

    private sealed class ProfileChoice
    {
        public BuildProfile Profile { get; }
        public CompilePreset Preset { get; }
        public ProfileChoice(BuildProfile profile) => Profile = profile;
        public ProfileChoice(CompilePreset preset) => Preset = preset;
        public override string ToString() => Profile?.Name ?? $"Preset: {Preset?.Name}";
    }

    private sealed class ToolEditor
    {
        private readonly List<ParameterEditor> _parameters = new();
        private readonly TextBox _customArguments;
        public CompileTool Tool { get; }
        public Control Content { get; }
        public CheckBox RunCheck { get; }
        public bool ShouldRun => RunCheck?.IsChecked == true;

        public string Arguments => Tool.Custom ? _customArguments.Text ?? string.Empty : string.Join(" ", _parameters.Select(x => x.GetArgument()).Where(x => x.Length > 0));

        public ToolEditor(CompileTool tool)
        {
            Tool = tool;
            var panel = new StackPanel { Margin = new Thickness(8), Spacing = 5 };
            if (Tool.Custom)
            {
                _customArguments = new TextBox { AcceptsReturn = true, MinHeight = 180, TextWrapping = global::Avalonia.Media.TextWrapping.Wrap };
                panel.Children.Add(_customArguments);
            }
            else
            {
                foreach (var parameter in tool.Parameters)
                {
                    var row = new ParameterEditor(parameter);
                    _parameters.Add(row);
                    panel.Children.Add(row.Row);
                }
            }
            Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = global::Avalonia.Controls.Primitives.ScrollBarVisibility.Auto };
            RunCheck = new CheckBox { Content = tool.Name, IsChecked = tool.Enabled };
        }

        public void SetArguments(string arguments)
        {
            if (Tool.Custom) { _customArguments.Text = arguments; return; }
            var parts = (arguments ?? string.Empty).SplitWithQuotes().ToList();
            foreach (var parameter in _parameters) parameter.SetArguments(parts);
        }
    }

    private sealed class ParameterEditor
    {
        private readonly CompileParameter _parameter;
        private readonly CheckBox _enabled;
        private readonly Control _value;
        public StackPanel Row { get; }

        public ParameterEditor(CompileParameter parameter)
        {
            _parameter = parameter;
            _enabled = new CheckBox { IsChecked = parameter.Enabled, VerticalAlignment = VerticalAlignment.Center };
            _enabled.IsCheckedChanged += (_, _) => _value.IsEnabled = _enabled.IsChecked == true;
            _value = CreateValueControl(parameter);
            _value.IsEnabled = parameter.Enabled;
            Row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
            Row.Children.Add(_enabled);
            Row.Children.Add(new TextBlock { Text = parameter.Flag, Width = 100, VerticalAlignment = VerticalAlignment.Center });
            Row.Children.Add(new TextBlock { Text = parameter.Name, Width = 160, VerticalAlignment = VerticalAlignment.Center });
            Row.Children.Add(_value);
        }

        public string GetArgument()
        {
            if (_enabled.IsChecked != true) return string.Empty;
            var value = _value switch
            {
                CheckBox check => check.IsChecked == true ? null : "!",
                ComboBox combo => combo.SelectedItem?.ToString(),
                TextBox text => text.Text,
                NumericUpDown numeric => numeric.Value?.ToString(System.Globalization.CultureInfo.InvariantCulture),
                _ => null
            };
            if (_parameter.Type == CompileParameterType.Checkbox)
                return value == "!" ? string.Empty : _parameter.Flag;
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            return string.IsNullOrWhiteSpace(_parameter.Flag) ? value : $"{_parameter.Flag} {value}";
        }

        public void SetArguments(List<string> args)
        {
            var index = args.IndexOf(_parameter.Flag);
            var present = index >= 0;
            _enabled.IsChecked = present;
            if (!present) return;
            var valueIndex = index + 1;
            var value = valueIndex < args.Count && !args[valueIndex].StartsWith("-", StringComparison.Ordinal) ? args[valueIndex] : string.Empty;
            switch (_value)
            {
                case CheckBox check: check.IsChecked = true; break;
                case ComboBox combo: combo.SelectedItem = combo.Items.Cast<object>().FirstOrDefault(x => x?.ToString() == value); break;
                case TextBox text: text.Text = value; break;
                case NumericUpDown numeric when decimal.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsed): numeric.Value = parsed; break;
            }
        }

        private static Control CreateValueControl(CompileParameter parameter)
        {
            if (parameter.Type == CompileParameterType.Checkbox) return new CheckBox { IsChecked = true, Width = 180 };
            if (parameter.Type == CompileParameterType.Choice)
            {
                var combo = new ComboBox { Width = 180, ItemsSource = parameter.Options };
                combo.SelectedItem = parameter.ChoiceValue;
                return combo;
            }
            if (parameter.Type == CompileParameterType.Decimal)
                return new NumericUpDown { Width = 180, Minimum = parameter.Min, Maximum = parameter.Max, Increment = 1, FormatString = $"F{Math.Max(0, parameter.Precision)}", Value = parameter.DecimalValue };
            return new TextBox { Width = 180, Text = parameter.Value ?? string.Empty };
        }
    }
}
