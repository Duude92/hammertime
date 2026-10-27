using Veldrid;

namespace Sledge.Rendering.Viewports
{
    public interface IViewportFactory
    {
        public IViewport CreateViewport(GraphicsDevice device, GraphicsDeviceOptions options, TextureSampleCount sampleCount);
    }
}
