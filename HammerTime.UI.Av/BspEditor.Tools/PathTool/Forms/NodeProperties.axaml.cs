using Avalonia;
using Sledge.BspEditor.Tools.PathTool;
using Sledge.BspEditor.Tools;
using UI.Common;
using UI.BspEditor.Tools.PathTool.Forms;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Sledge.BspEditor.Tools.Draggable;
using Sledge.Common;
using System;
using System.Threading.Tasks;

namespace UI.BspEditor.Tools.PathTool.Forms;

public partial class NodeProperties : Window, IForm
{
    private PathNodeHandle _handle;

    public NodeProperties()
    {
        InitializeComponent();
    }

    public NodeProperties(PathNodeHandle handle) : this()
    {
        _handle = handle ?? throw new ArgumentNullException(nameof(handle));
        nameBox.Text = handle.Name;

        FillProperty(handle, "speed", speedBox);
        FillProperty(handle, "yaw_speed", yawBox);
        FillProperty(handle, "wait", waitBox);

        if (handle.Properties.TryGetValue("spawnflags", out var spawnString) && int.TryParse(spawnString, out var spawnFlags))
        {
            retriggerCheck.IsChecked = (spawnFlags & 0x1) != 0;
        }
    }

    public async Task<DialogResult> ShowDialogAsync()
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner == null)
        {
            throw new InvalidOperationException("The Avalonia application has no main window to own the node properties dialog.");
        }

        return await ShowDialog<DialogResult>(owner);
    }

    DialogResult IForm.ShowDialog()
    {
        throw new NotSupportedException("Use ShowDialogAsync for Avalonia windows.");
    }

    private void OkClicked(object? sender, RoutedEventArgs e)
    {
        _handle.Name = nameBox.Text ?? string.Empty;
        ReadProperty(_handle, "speed", speedBox);
        ReadProperty(_handle, "yaw_speed", yawBox);
        ReadProperty(_handle, "wait", waitBox);

        var properties = _handle.Properties;
        var spawnFlags = properties.TryGetValue("spawnflags", out var spawnString) && int.TryParse(spawnString, out var parsedFlags)
            ? parsedFlags
            : 0;
        spawnFlags = retriggerCheck.IsChecked == true ? spawnFlags | 0x1 : spawnFlags & ~0x1;

        if (spawnFlags == 0) properties.Remove("spawnflags");
        else properties["spawnflags"] = spawnFlags.ToString();

        Close(DialogResult.OK);
    }

    private void CancelClicked(object? sender, RoutedEventArgs e)
    {
        Close(DialogResult.Cancel);
    }

    private static void FillProperty(PathNodeHandle handle, string property, TextBox box)
    {
        box.Text = handle.Properties.TryGetValue(property, out var value) ? value : "0";
    }

    private static void ReadProperty(PathNodeHandle handle, string property, TextBox box)
    {
        if (!float.TryParse(box.Text, out var value)) return;
        if (value == 0)
        {
            handle.Properties.Remove(property);
            return;
        }

        handle.Properties[property] = box.Text;
    }

    bool IControl.InvokeRequired => !Dispatcher.UIThread.CheckAccess();

    bool IControl.IsHandleCreated => true;

    object IControl.Invoke(Delegate method)
    {
        if (Dispatcher.UIThread.CheckAccess()) return method.DynamicInvoke();
        return ((IControl)this).EndInvoke(((IControl)this).BeginInvoke(method));
    }

    IAsyncResult IControl.BeginInvoke(Delegate method)
    {
        var completion = new TaskCompletionSource<object>();
        Dispatcher.UIThread.Post(() =>
        {
            try
            {
                completion.SetResult(method.DynamicInvoke());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        return completion.Task;
    }

    object IControl.EndInvoke(IAsyncResult result)
    {
        return ((Task<object>)result).GetAwaiter().GetResult();
    }
}
