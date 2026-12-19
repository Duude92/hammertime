using System;
using UI.Rendering.Viewports;
using Sledge.Rendering.Viewports;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Veldrid;

namespace UI.Rendering.Viewports
{
    [Export(typeof(IViewportFactory))]
    internal class ViewportFactory : IViewportFactory
    {
        public IViewport CreateViewport(GraphicsDevice device, GraphicsDeviceOptions options, TextureSampleCount sampleCount)
        {
            return new Viewport(device, options, sampleCount);
        }
    }
}
