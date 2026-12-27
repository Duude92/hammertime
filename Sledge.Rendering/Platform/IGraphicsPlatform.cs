using System;
using Veldrid;

namespace Sledge.Rendering.Platform
{
    /// <summary>
    /// Abstracts OS-specific Veldrid graphics device creation, feature detection, and swapchain surface binding.
    /// </summary>
    public interface IGraphicsPlatform
    {
        GraphicsDevice CreateGraphicsDevice(GraphicsDeviceOptions options);
        void DetectFeatures(GraphicsDevice device);
        SwapchainSource CreateSwapchainSource(IntPtr nativeWindowHandle, IntPtr nativeDisplayHandle = default);
    }
}
