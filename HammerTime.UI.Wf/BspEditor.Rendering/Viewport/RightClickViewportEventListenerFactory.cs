using System.Collections.Generic;
using Sledge.BspEditor.Rendering;
using UI.BspEditor.Rendering.Viewport;
using Sledge.BspEditor.Rendering.Viewport;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Rendering.Viewport
{
    [Export(typeof(IViewportEventListenerFactory))]
    public class RightClickViewportEventListenerFactory : IViewportEventListenerFactory
    {
        public IEnumerable<IViewportEventListener> Create(IMapViewport viewport)
        {
            yield return new RightClickViewportListener(viewport);
        }
    }
}
