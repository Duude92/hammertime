using Sledge.Rendering.Engine;
using System.Collections.Generic;

namespace Sledge.BspEditor.Rendering.Viewport
{
    public interface IViewportMapDocumentControlFactory
    {
        public IViewportMapDocumentControl Create(EngineInterface engine, IEnumerable<IViewportEventListenerFactory> listeners);
    }
}
