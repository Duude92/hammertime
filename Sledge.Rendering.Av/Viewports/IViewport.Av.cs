using Avalonia.Controls;

namespace Sledge.Avalonia.Rendering.Viewports
{
    public interface IViewport : Sledge.Rendering.Viewports.IViewport
    {
        Control Control { get; }

    }
}