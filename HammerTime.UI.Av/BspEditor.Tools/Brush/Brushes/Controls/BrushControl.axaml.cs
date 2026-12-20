using Avalonia;
using UI.BspEditor.Tools.Brush.Brushes.Controls;
using UI.BspEditor.Tools;
using Sledge.BspEditor.Tools;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Sledge.BspEditor.Tools.Brush;
using Sledge.BspEditor.Tools.Brush.Brushes.Controls;

namespace UI.BspEditor.Tools;

public partial class BrushControl : UserControl, IBrushControl
{
	public bool Enabled
    {
        get => IsEnabled;
        set => IsEnabled = value;
    }

    public event IBrushControl.ValuesChangedEventHandler ValuesChanged;

	protected virtual void OnValuesChanged(IBrush brush)
	{
		ValuesChanged?.Invoke(this, brush);
	}

	protected readonly IBrush Brush;

	private BrushControl()
	{
	}

	protected BrushControl(IBrush brush)
	{
		Brush = brush;
	}
}
