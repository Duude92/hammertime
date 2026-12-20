using Avalonia.Controls;
using Sledge.BspEditor.Tools.PathTool;
using Sledge.BspEditor.Tools;
using UI.BspEditor.Tools.PathTool.Forms;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Primitives.MapObjectData;
using Sledge.BspEditor.Tools.Draggable;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Context;
using System;
using System.ComponentModel.Composition;
using System.Numerics;
using static Sledge.BspEditor.Tools.Draggable.PathState;

namespace UI.BspEditor.Tools.PathTool.Forms;

[Export(typeof(IDialog))]
public partial class PathProperties : Window, IDialog
{
    private PathState _state;
    private Vector3 _position;

    [Import("Shell", typeof(Window))]
    private Lazy<Window> _parent;

    public bool Visible => IsVisible;

    public PathProperties()
    {
        InitializeComponent();
    }

    public PathProperties(PathState path) : this()
    {
        InitializeForm(path);
    }

    private void InitializeForm(PathState path)
    {
        _state = path;
        _position = path.Property.Position;
        nameBox.Text = path.Property.Name;
        classBox.SelectedItem = string.IsNullOrEmpty(path.Property.ClassName) ? "path_corner" : path.Property.ClassName;
        OneWay.IsChecked = path.Property.Direction == Path.PathDirection.OneWay;
        Circular.IsChecked = path.Property.Direction == Path.PathDirection.Circular;
        PP.IsChecked = path.Property.Direction == Path.PathDirection.PingPong;
    }

    private void OkClicked(object? sender, RoutedEventArgs e)
    {
        var property = new PathProperty
        {
            Name = nameBox.Text?.Trim() ?? string.Empty,
            ClassName = classBox.SelectedItem?.ToString()?.Trim() ?? string.Empty,
            Direction = OneWay.IsChecked == true
                ? Path.PathDirection.OneWay
                : Circular.IsChecked == true
                    ? Path.PathDirection.Circular
                    : Path.PathDirection.PingPong,
            Position = _position
        };

        _state.Property = property;
        Close();
    }

    private void CancelClicked(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    public void SetVisible(IContext context, bool visible)
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (visible)
            {
                InitializeForm(context.Get<PathState>("PathState"));
                if (!IsVisible)
                {
                    var owner = _parent?.Value;
                    if (owner == null) Show();
                    else Show(owner);
                }
            }
            else
            {
                Hide();
            }
        });
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        e.Cancel = true;
        Oy.Publish("Context:Remove", new ContextInfo("BspEditor:PathPropertiesShow"));
    }

    public bool IsInContext(IContext context)
    {
        return context.HasAny("BspEditor:PathPropertiesShow");
    }
}
