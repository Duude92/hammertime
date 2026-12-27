using System;
using Sledge.Rendering.Engine;
using Veldrid;

namespace Sledge.Rendering.Platform
{
    /// <summary>
    /// Non-Windows Veldrid graphics platform (Vulkan on Linux, Metal on macOS).
    /// </summary>
    public sealed class NonWindowsGraphicsPlatform : IGraphicsPlatform
    {
        public GraphicsDevice CreateGraphicsDevice(GraphicsDeviceOptions options)
        {
#if OS_OSX
            return GraphicsDevice.CreateMetal(options);
#else
            return GraphicsDevice.CreateVulkan(options);
#endif
        }

        public void DetectFeatures(GraphicsDevice device)
        {
            Features.DirectX10 = false;
            Features.DirectX11 = false;
            Features.DirectX10OrHigher = false;
            Features.DirectX11OrHigher = false;
            Features.IndirectBuffers = device?.Features.DrawIndirect ?? false;
        }

        public SwapchainSource CreateSwapchainSource(IntPtr nativeWindowHandle, IntPtr nativeDisplayHandle = default)
        {
#if OS_OSX
            return SwapchainSource.CreateNSWindow(nativeWindowHandle);
#elif OS_LINUX
            if (nativeDisplayHandle == IntPtr.Zero)
            {
                throw new PlatformNotSupportedException("An X11 display handle is required to create a Linux swapchain.");
            }
            return SwapchainSource.CreateXlib(nativeDisplayHandle, nativeWindowHandle);
#else
            throw new PlatformNotSupportedException("Swapchain creation is not implemented for this operating system.");
#endif
        }
    }
}
