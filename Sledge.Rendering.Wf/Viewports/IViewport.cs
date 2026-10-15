using System;
using System.Windows.Forms;
using Sledge.Rendering.Cameras;
using Sledge.Rendering.Overlay;
using Veldrid;

namespace Sledge.Windows.Rendering.Viewports
{
    public interface IViewport : Sledge.Rendering.Viewports.IViewport
    {
        Control Control { get; }
    }
}