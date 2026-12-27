using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Sledge.Common.Shell.Documents;

namespace Sledge.Common.Platform.Fallback
{
    /// <summary>
    /// Portable safe fallback used when the runtime OS does not match the compiled platform backend.
    /// </summary>
    public sealed class FallbackPlatformServices : IPlatformServices
    {
        public INativeWindowPlatform Window { get; } = new FallbackNativeWindowPlatform();
        public IFileAssociationPlatform FileAssociations { get; } = new FallbackFileAssociationPlatform();
        public INativeMemoryPlatform Memory { get; } = new ManagedNativeMemoryPlatform();
        public IShellProcessPlatform Shell { get; } = new FallbackShellProcessPlatform();
    }

    internal sealed class FallbackNativeWindowPlatform : INativeWindowPlatform
    {
        public void SetHitTestTransparent(IntPtr windowHandle, bool transparent) { }
        public void ClipCursorToWindow(IntPtr windowHandle, int inset = 2) { }
        public void ReleaseCursorClip() { }
        public bool SetCursorPosition(int screenX, int screenY) => false;
        public (int X, int Y) GetScrollPosition(IntPtr windowHandle) => (0, 0);
        public void SetScrollPosition(IntPtr windowHandle, int x, int y) { }
        public bool IsKeyDown(int virtualKeyCode) => false;
        public bool IsKeyToggled(int virtualKeyCode) => false;
        public void SetWindowDarkMode(IntPtr windowHandle, bool enabled) { }
    }

    internal sealed class FallbackFileAssociationPlatform : IFileAssociationPlatform
    {
        public void RegisterExtensions(string programId, string programVersion, string executablePath, IEnumerable<FileExtensionInfo> extensions) { }
        public void AssociateExtensions(string programId, string programVersion, IEnumerable<string> extensions) { }
        public IEnumerable<string> GetRegisteredExtensions(string programId, string programVersion, IEnumerable<string> candidateExtensions) => Enumerable.Empty<string>();
    }

    internal sealed class FallbackShellProcessPlatform : IShellProcessPlatform
    {
        public (string FileName, string Arguments) BuildShellCommand(string command) => (string.Empty, command);
        public void SchedulePostExitFileCopy(string sourceDirectory, string destinationDirectory) { }
        public void SchedulePostExitFileDelete(IEnumerable<string> filePaths, int delaySeconds = 2) { }

        public void OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return;
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
    }
}
