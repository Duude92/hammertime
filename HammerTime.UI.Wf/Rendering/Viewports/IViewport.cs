using System;
using UI.Windows.Rendering.Viewports;
using System.Windows.Forms;
using Sledge.Rendering.Cameras;
using Sledge.Rendering.Overlay;
using Veldrid;

namespace UI.Windows.Rendering.Viewports
{
    public interface IViewport : Sledge.Rendering.Viewports.IViewport
    {
        Control Control { get; }
    }
}
