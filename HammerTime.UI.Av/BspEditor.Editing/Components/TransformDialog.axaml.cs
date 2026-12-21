using Avalonia;
using Sledge.BspEditor.Editing;
using UI.Common;
using UI.BspEditor.Editing.Components;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Sledge.BspEditor.Editing.DialogApi;
using Sledge.Common;
using Sledge.Common.Translations;
using Sledge.DataStructures.Geometric;
using System;
using System.Numerics;
using System.Threading.Tasks;
using static Sledge.BspEditor.Editing.DialogApi.ITransformDialog;

namespace UI.BspEditor.Editing.Components;

public partial class TransformDialog : Window, ITransformDialog, IManualTranslate
{
    private readonly Box _source;
    private decimal _zeroValue;

    public Vector3 TransformValue
    {
        get => new((float)ValueX.Value.GetValueOrDefault(), (float)ValueY.Value.GetValueOrDefault(), (float)ValueZ.Value.GetValueOrDefault());
        set
        {
            ValueX.Value = (decimal)value.X;
            ValueY.Value = (decimal)value.Y;
            ValueZ.Value = (decimal)value.Z;
        }
    }

    public TransformType Type
    {
        get => RotateRadio.IsChecked == true ? TransformType.Rotate : ScaleRadio.IsChecked == true ? TransformType.Scale : TransformType.Translate;
        set
        {
            RotateRadio.IsChecked = value == TransformType.Rotate;
            TranslateRadio.IsChecked = value == TransformType.Translate;
            ScaleRadio.IsChecked = value == TransformType.Scale;
            UpdateType();
        }
    }

    public TransformDialog(Box source)
    {
        _source = source;
        InitializeComponent();
        UpdateType();
    }

    public void Translate(ITranslationStringProvider strings)
    {
        var prefix = GetType().FullName;
        Dispatcher.UIThread.Post(() =>
        {
            Title = strings.GetString(prefix, "Title");
            var source = strings.GetString(prefix, "Source");
            SourceXButton.Content = SourceYButton.Content = SourceZButton.Content = source;
            RotateRadio.Content = strings.GetString(prefix, "Rotate");
            TranslateRadio.Content = strings.GetString(prefix, "Translate");
            ScaleRadio.Content = strings.GetString(prefix, "Scale");
            OkButton.Content = strings.GetString(prefix, "OK");
            CancelButton.Content = strings.GetString(prefix, "Cancel");
        });
    }

    public async Task<DialogResult> ShowDialogAsync()
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner == null) throw new InvalidOperationException("The Avalonia application has no main window to own the transform dialog.");
        return await ShowDialog<DialogResult>(owner);
    }

    public async Task ShowCannotScaleByZeroAsync(string message, string title)
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner == null) throw new InvalidOperationException("The Avalonia application has no main window to own the validation dialog.");
        var alert = new Window
        {
            Title = title,
            Width = 380,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            Content = new StackPanel
            {
                Margin = new Thickness(12),
                Spacing = 12,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
                    new Button { Content = "OK", HorizontalAlignment = HorizontalAlignment.Right }
                }
            }
        };
        var button = ((StackPanel)alert.Content).Children[1] as Button;
        button.Click += (_, _) => alert.Close();
        await alert.ShowDialog(owner);
    }

    public Matrix4x4 GetTransformation(Box selectionBox)
    {
        var value = TransformValue;
        switch (Type)
        {
            case TransformType.Rotate:
                var radians = value * (float)Math.PI / 180;
                var rotateMove = Matrix4x4.CreateTranslation(selectionBox.Center);
                var rotate = Matrix4x4.CreateFromQuaternion(Quaternion.CreateFromYawPitchRoll(radians.Y, radians.X, radians.Z));
                var rotateBack = Matrix4x4.CreateTranslation(-selectionBox.Center);
                return rotateBack * rotate * rotateMove;
            case TransformType.Translate:
                return Matrix4x4.CreateTranslation(value);
            case TransformType.Scale:
                if (Math.Abs(value.X) < 0.001 || Math.Abs(value.Y) < 0.001 || Math.Abs(value.Z) < 0.001)
                    throw new CannotScaleByZeroException();
                var scaleMove = Matrix4x4.CreateTranslation(-selectionBox.Center);
                var scale = Matrix4x4.CreateScale(value);
                var scaleBack = Matrix4x4.CreateTranslation(selectionBox.Center);
                return scaleMove * scale * scaleBack;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void UpdateType()
    {
        var isTranslate = Type == TransformType.Translate;
        var isScale = Type == TransformType.Scale;
        SourceXButton.IsVisible = SourceYButton.IsVisible = SourceZButton.IsVisible = isTranslate;
        ZeroXButton.Content = ZeroYButton.Content = ZeroZButton.Content = isScale ? "1" : "0";
        if (isScale)
        {
            if (ValueX.Value == 0) ValueX.Value = 1;
            if (ValueY.Value == 0) ValueY.Value = 1;
            if (ValueZ.Value == 0) ValueZ.Value = 1;
            _zeroValue = 1;
        }
        else
        {
            if (ValueX.Value == 1) ValueX.Value = 0;
            if (ValueY.Value == 1) ValueY.Value = 0;
            if (ValueZ.Value == 1) ValueZ.Value = 0;
            _zeroValue = 0;
        }
    }

    private void TypeChanged(object sender, RoutedEventArgs e) => UpdateType();
    private void ZeroX(object sender, RoutedEventArgs e) => ValueX.Value = _zeroValue;
    private void ZeroY(object sender, RoutedEventArgs e) => ValueY.Value = _zeroValue;
    private void ZeroZ(object sender, RoutedEventArgs e) => ValueZ.Value = _zeroValue;
    private void SourceX(object sender, RoutedEventArgs e) => ValueX.Value = (decimal)_source.Width;
    private void SourceY(object sender, RoutedEventArgs e) => ValueY.Value = (decimal)_source.Length;
    private void SourceZ(object sender, RoutedEventArgs e) => ValueZ.Value = (decimal)_source.Height;
    private void Accept(object sender, RoutedEventArgs e) => Close(DialogResult.OK);
    private void Cancel(object sender, RoutedEventArgs e) => Close(DialogResult.Cancel);
}
