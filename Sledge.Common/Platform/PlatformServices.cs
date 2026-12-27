using System;
using Sledge.Common.Platform.Fallback;
#if OS_WINDOWS
using Sledge.Common.Platform.Windows;
#elif OS_LINUX || OS_OSX
using Sledge.Common.Platform.Posix;
#endif

namespace Sledge.Common.Platform
{
    /// <summary>
    /// Central entry point for OS-specific platform services.
    /// Selects the compiled OS implementation by default and can be overridden via <see cref="Initialize"/>.
    /// </summary>
    public static class PlatformServices
    {
        private static readonly object Lock = new object();
        private static IPlatformServices _current;

        public static IPlatformServices Current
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

        public static INativeWindowPlatform Window => Current.Window;
        public static IFileAssociationPlatform FileAssociations => Current.FileAssociations;
        public static INativeMemoryPlatform Memory => Current.Memory;
        public static IShellProcessPlatform Shell => Current.Shell;

        /// <summary>
        /// Replaces the active platform implementation (for example, to plug in a custom desktop backend or unit-test double).
        /// </summary>
        public static void Initialize(IPlatformServices services)
        {
            if (services == null) throw new ArgumentNullException(nameof(services));
            lock (Lock)
            {
                _current = services;
            }
        }

        private static IPlatformServices CreateDefault()
        {
#if OS_WINDOWS
            if (OperatingSystem.IsWindows())
            {
                return new WindowsPlatformServices();
            }
#elif OS_LINUX || OS_OSX
            if (OperatingSystem.IsLinux() || OperatingSystem.IsMacOS())
            {
                return new PosixPlatformServices();
            }
#endif
            return new FallbackPlatformServices();
        }
    }
}
