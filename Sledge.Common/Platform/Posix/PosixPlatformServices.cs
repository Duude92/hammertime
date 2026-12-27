#if OS_LINUX || OS_OSX
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Sledge.Common.Shell.Documents;

namespace Sledge.Common.Platform.Posix
{
    /// <summary>
    /// POSIX (Linux / macOS) implementation of <see cref="IPlatformServices"/>.
    /// Compiled when <c>OS_LINUX</c> or <c>OS_OSX</c> is defined.
    /// Windowing and file-association methods provide clean extension points for X11/Wayland/AppKit/XDG integration.
    /// </summary>
    public sealed class PosixPlatformServices : IPlatformServices
    {
        public INativeWindowPlatform Window { get; } = new PosixNativeWindowPlatform();
        public IFileAssociationPlatform FileAssociations { get; } = new PosixFileAssociationPlatform();
        public INativeMemoryPlatform Memory { get; } = new ManagedNativeMemoryPlatform();
        public IShellProcessPlatform Shell { get; } = new PosixShellProcessPlatform();
    }

    internal sealed class PosixNativeWindowPlatform : INativeWindowPlatform
    {
        public void SetHitTestTransparent(IntPtr windowHandle, bool transparent)
        {
            // No-op stub: implement via X11 input shape (XShapeCombineRectangles) / Wayland / NSView when porting viewports.
        }

        public void ClipCursorToWindow(IntPtr windowHandle, int inset = 2)
        {
            // No-op stub: implement via XGrabPointer / Wayland pointer-constraints / CGAssociateMouseAndMouseCursorPosition.
        }

        public void ReleaseCursorClip()
        {
            // No-op stub: release pointer grab/confinement on X11/Wayland/macOS.
        }

        public bool SetCursorPosition(int screenX, int screenY)
        {
            // No-op stub: implement via XWarpPointer / CGWarpMouseCursorPosition.
            return false;
        }

        public (int X, int Y) GetScrollPosition(IntPtr windowHandle) => (0, 0);

        public void SetScrollPosition(IntPtr windowHandle, int x, int y)
        {
        }

        public bool IsKeyDown(int virtualKeyCode) => false;

        public bool IsKeyToggled(int virtualKeyCode) => false;

        public void SetWindowDarkMode(IntPtr windowHandle, bool enabled)
        {
        }
    }

    internal sealed class PosixFileAssociationPlatform : IFileAssociationPlatform
    {
        public void RegisterExtensions(string programId, string programVersion, string executablePath, IEnumerable<FileExtensionInfo> extensions)
        {
            // No-op stub: implement via ~/.local/share/applications/*.desktop + xdg-mime (Linux) or LaunchServices (macOS).
        }

        public void AssociateExtensions(string programId, string programVersion, IEnumerable<string> extensions)
        {
        }

        public IEnumerable<string> GetRegisteredExtensions(string programId, string programVersion, IEnumerable<string> candidateExtensions)
        {
            return Enumerable.Empty<string>();
        }
    }

    internal sealed class PosixShellProcessPlatform : IShellProcessPlatform
    {
        public (string FileName, string Arguments) BuildShellCommand(string command)
        {
            return ("/bin/sh", $"-c {EscapeSingleQuoted(command)}");
        }

        public void SchedulePostExitFileCopy(string sourceDirectory, string destinationDirectory)
        {
            var src = sourceDirectory.TrimEnd('/', '\\');
            var dst = destinationDirectory.TrimEnd('/', '\\');
            var cmd = $"cp -f {EscapeSingleQuoted(src)}/* {EscapeSingleQuoted(dst)}/";
            Process.Start(new ProcessStartInfo
            {
                FileName = "/bin/sh",
                Arguments = $"-c {EscapeSingleQuoted(cmd)}",
                UseShellExecute = false
            });
        }

        public void SchedulePostExitFileDelete(IEnumerable<string> filePaths, int delaySeconds = 2)
        {
            var files = filePaths.Where(f => !string.IsNullOrWhiteSpace(f)).ToList();
            if (files.Count == 0) return;

            var escapedFiles = string.Join(" ", files.Select(EscapeSingleQuoted));
            var cmd = $"sleep {delaySeconds} && rm -f {escapedFiles}";
            Process.Start(new ProcessStartInfo
            {
                FileName = "/bin/sh",
                Arguments = $"-c {EscapeSingleQuoted(cmd)}",
                UseShellExecute = false
            });
        }

        public void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
#if OS_OSX
            Process.Start(new ProcessStartInfo("open", url) { UseShellExecute = false });
#else
            Process.Start(new ProcessStartInfo("xdg-open", url) { UseShellExecute = false });
#endif
        }

        private static string EscapeSingleQuoted(string value)
        {
            return "'" + (value ?? string.Empty).Replace("'", "'\\''") + "'";
        }
    }
}
#endif
