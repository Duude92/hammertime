using Sledge.Rendering.Engine;
using Sledge.Rendering.Interfaces;
using Sledge.Rendering.Pipelines;
using Sledge.Rendering.Renderables;
using Sledge.Rendering.Viewports;
using System.Collections.Generic;


namespace Sledge.Rendering.Overlay
{
    public interface IViewportOverlay : IRenderable, IUpdateable
    {
        public void Build(IEnumerable<IOverlayRenderable> builders);

    }
}
