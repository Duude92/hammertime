using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Rendering.Resources;
using Sledge.Rendering.Cameras;
using Sledge.Rendering.Overlay;
using Sledge.Rendering.Resources;
using Sledge.Rendering.Viewports;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools
{
    public interface IBaseTool
    {
        public bool RenderedByDefault { get; }
        public void Render(BufferBuilder builder, ResourceCollector resourceCollector);
        public void Render(IViewport viewport, OrthographicCamera camera, Vector3 worldMin, Vector3 worldMax, I2DRenderer im);
        public void Render(IViewport viewport, PerspectiveCamera camera, I2DRenderer im);

    }
}
