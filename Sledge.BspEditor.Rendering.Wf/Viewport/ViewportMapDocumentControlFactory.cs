using Sledge.Rendering.Engine;
using System.Collections.Generic;
using System.ComponentModel.Composition;

namespace Sledge.BspEditor.Rendering.Viewport
{
    [Export(typeof(IViewportMapDocumentControlFactory))]
    internal class ViewportMapDocumentControlFactory : IViewportMapDocumentControlFactory
    {
        public IViewportMapDocumentControl Create(EngineInterface engine, IEnumerable<IViewportEventListenerFactory> listeners)
        {
            return new ViewportMapDocumentControl(engine, listeners);
        }
    }
}
