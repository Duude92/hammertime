#if OS_WINDOWS
using SharpDX.Direct3D;
#endif

namespace Sledge.Rendering.Engine
{
    public static class Features
    {
#if OS_WINDOWS
        public static FeatureLevel FeatureLevel { get; set; }
#endif

        public static bool IndirectBuffers { get; set; }

        public static bool DirectX10 { get; set; }
        public static bool DirectX11 { get; set; }
        public static bool DirectX10OrHigher { get; set; }
        public static bool DirectX11OrHigher { get; set; }
    }
}
