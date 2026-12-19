using System.ComponentModel.Composition;
using UI.Rendering.Viewports;
using Sledge.Rendering.Viewports;
using Veldrid;

namespace UI.Rendering.Viewports
{
    [Export(typeof(IViewportFactory))]
    internal class ViewportFactory : IViewportFactory
    {
        public Sledge.Rendering.Viewports.IViewport CreateViewport(GraphicsDevice device, GraphicsDeviceOptions options, TextureSampleCount sampleCount)
        {
            var viewport = new ViewportAv();
            viewport.CreateViewportHost(device, options, sampleCount);
            return viewport;
        }
    }
}
