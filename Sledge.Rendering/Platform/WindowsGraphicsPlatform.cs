#if OS_WINDOWS
using System;
using System.Diagnostics;
using SharpDX.Direct3D;
using Sledge.Rendering.Engine;
using Veldrid;

namespace Sledge.Rendering.Platform
{
    /// <summary>
    /// Windows Direct3D 11 / Win32 implementation of <see cref="IGraphicsPlatform"/>.
    /// Only compiled when <c>OS_WINDOWS</c> is defined.
    /// </summary>
    public sealed class WindowsGraphicsPlatform : IGraphicsPlatform
    {
        private static readonly IntPtr HInstance = Process.GetCurrentProcess().Handle;

        public GraphicsDevice CreateGraphicsDevice(GraphicsDeviceOptions options)
        {
            return GraphicsDevice.CreateD3D11(options);
        }

        public void DetectFeatures(GraphicsDevice device)
        {
            var dev = device.GetType().GetProperty("Device");
            var dxd = dev?.GetValue(device) as SharpDX.Direct3D11.Device;
            var fl = dxd?.FeatureLevel ?? FeatureLevel.Level_10_0; // Just assume it's DX10, whatever
            if (fl < FeatureLevel.Level_10_0)
            {
                throw new NotSupportedException($"Sledge requires DirectX 10, but your computer only has version {fl}.");
            }

            Features.FeatureLevel = fl;
            Features.DirectX10 = fl >= FeatureLevel.Level_10_0 && fl < FeatureLevel.Level_11_0;
            Features.DirectX11 = fl >= FeatureLevel.Level_11_0 && fl < FeatureLevel.Level_12_0;
            Features.DirectX10OrHigher = fl >= FeatureLevel.Level_10_0;
            Features.DirectX11OrHigher = fl >= FeatureLevel.Level_11_0;
            Features.IndirectBuffers = Features.DirectX11OrHigher;
        }

        public SwapchainSource CreateSwapchainSource(IntPtr nativeWindowHandle, IntPtr nativeDisplayHandle = default)
        {
            return SwapchainSource.CreateWin32(nativeWindowHandle, HInstance);
        }
    }
}
#endif
