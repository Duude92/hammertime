using Sledge.Rendering.Engine;
using Sledge.BspEditor.Rendering;
using UI.BspEditor.Rendering.Viewport;
using Sledge.BspEditor.Rendering.Viewport;
using System.Collections.Generic;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Rendering.Viewport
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
