using System;
using Sledge.Rendering.Cameras;
using Sledge.Rendering.Overlay;
using Veldrid;

namespace Sledge.Rendering.Viewports
{
    public interface IViewport : IRenderTarget, IDisposable
    {
        int ID { get; }

        int Width { get; }
        int Height { get; }
        bool IsFocused { get; }

        ICamera Camera { get; set; }
        IViewportOverlay Overlay { get; }
        Framebuffer ViewportFramebuffer { get; }
		public Resources.Texture ViewportRenderTexture { get; }
		void InitFramebuffer(TextureSampleCount sampleCount);
        void ResolveRenderTexture(CommandList commandList);
        void InitSwapchain();
        T GetControl<T>() where T : class;

        void Update(long frame);
        event EventHandler<long> OnUpdate;
        event EventHandler Disposed;
    }
}