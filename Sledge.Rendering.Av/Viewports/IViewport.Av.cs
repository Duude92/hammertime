using Avalonia.Controls;

namespace Sledge.Rendering.Viewports
{
    public interface IAvaloniaViewport : IViewport
    {
        Control Control { get; }

    }
}