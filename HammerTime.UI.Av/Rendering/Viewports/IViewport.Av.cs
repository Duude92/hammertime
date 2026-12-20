using Avalonia.Controls;
using UI.Rendering.Viewports;
using Sledge.Rendering.Viewports;

namespace UI.Rendering.Viewports
{
    public interface IAvaloniaViewport : IViewport
    {
        Control Control { get; }

    }
}
