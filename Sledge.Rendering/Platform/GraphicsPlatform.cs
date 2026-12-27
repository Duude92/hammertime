using System;

namespace Sledge.Rendering.Platform
{
    /// <summary>
    /// Central entry point for OS-specific Veldrid graphics backend services.
    /// </summary>
    public static class GraphicsPlatform
    {
        private static readonly object Lock = new object();
        private static IGraphicsPlatform _current;

        public static IGraphicsPlatform Current
        {
            get
            {
                if (_current != null) return _current;
                lock (Lock)
                {
                    if (_current == null)
                    {
                        _current = CreateDefault();
                    }
                    return _current;
                }
            }
        }

        public static void Initialize(IGraphicsPlatform platform)
        {
            if (platform == null) throw new ArgumentNullException(nameof(platform));
            lock (Lock)
            {
                _current = platform;
            }
        }

        private static IGraphicsPlatform CreateDefault()
        {
#if OS_WINDOWS
            if (OperatingSystem.IsWindows())
            {
                return new WindowsGraphicsPlatform();
            }
#endif
            return new NonWindowsGraphicsPlatform();
        }
    }
}
