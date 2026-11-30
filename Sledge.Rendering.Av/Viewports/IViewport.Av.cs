using Avalonia.Controls;

namespace Sledge.Rendering.Viewports
{
    public interface IAvaloniaViewport : Sledge.Rendering.Viewports.IViewport
    {
        Control Control { get; }

    }
}