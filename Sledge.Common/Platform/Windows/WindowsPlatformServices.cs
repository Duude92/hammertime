#if OS_WINDOWS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Versioning;
using Microsoft.Win32;
using Sledge.Common.Shell.Documents;

namespace Sledge.Common.Platform.Windows
{
    /// <summary>
    /// Windows implementation of <see cref="IPlatformServices"/>.
    /// Only compiled when <c>OS_WINDOWS</c> is defined.
    /// </summary>
    [SupportedOSPlatform("windows")]
    public sealed class WindowsPlatformServices : IPlatformServices
    {
        public INativeWindowPlatform Window { get; } = new WindowsNativeWindowPlatform();
        public IFileAssociationPlatform FileAssociations { get; } = new WindowsFileAssociationPlatform();
        public INativeMemoryPlatform Memory { get; } = new WindowsNativeMemoryPlatform();
        public IShellProcessPlatform Shell { get; } = new WindowsShellProcessPlatform();
    }

    internal sealed class WindowsNativeWindowPlatform : INativeWindowPlatform
    {
        public void SetHitTestTransparent(IntPtr windowHandle, bool transparent)
        {
            if (windowHandle == IntPtr.Zero) return;

            var exStyle = WindowsNativeMethods.GetWindowLongPtr(windowHandle, WindowsNativeMethods.GwlExStyle).ToInt64();
            exStyle = transparent
                ? exStyle | WindowsNativeMethods.WsExTransparent
                : exStyle & ~WindowsNativeMethods.WsExTransparent;

            WindowsNativeMethods.SetWindowLongPtr(windowHandle, WindowsNativeMethods.GwlExStyle, new IntPtr(exStyle));
        }

        public void ClipCursorToWindow(IntPtr windowHandle, int inset = 2)
        {
            if (windowHandle == IntPtr.Zero) return;

            var origin = new WindowsNativeMethods.NativePoint { X = 0, Y = 0 };
            if (!WindowsNativeMethods.ClientToScreen(windowHandle, ref origin)) return;
            if (!WindowsNativeMethods.GetClientRect(windowHandle, out var rect)) return;

            var clipRect = new WindowsNativeMethods.NativeRect
            {
                Left = rect.Left + origin.X + inset,
                Top = rect.Top + origin.Y + inset,
                Right = rect.Right + origin.X - inset,
                Bottom = rect.Bottom + origin.Y - inset
            };

            if (clipRect.Right > clipRect.Left && clipRect.Bottom > clipRect.Top)
            {
                WindowsNativeMethods.ClipCursor(ref clipRect);
            }
        }

        public void ReleaseCursorClip()
        {
            WindowsNativeMethods.ClipCursor(IntPtr.Zero);
        }

        public bool SetCursorPosition(int screenX, int screenY)
        {
            return WindowsNativeMethods.SetCursorPos(screenX, screenY);
        }

        public (int X, int Y) GetScrollPosition(IntPtr windowHandle)
        {
            if (windowHandle == IntPtr.Zero) return (0, 0);
            return (
                WindowsNativeMethods.GetScrollPos(windowHandle, WindowsNativeMethods.SbHorz),
                WindowsNativeMethods.GetScrollPos(windowHandle, WindowsNativeMethods.SbVert)
            );
        }

        public void SetScrollPosition(IntPtr windowHandle, int x, int y)
        {
            if (windowHandle == IntPtr.Zero) return;
            WindowsNativeMethods.SetScrollPos(windowHandle, WindowsNativeMethods.SbHorz, x, true);
            WindowsNativeMethods.SetScrollPos(windowHandle, WindowsNativeMethods.SbVert, y, true);
        }

        public bool IsKeyDown(int virtualKeyCode)
        {
            return (WindowsNativeMethods.GetKeyState(virtualKeyCode) & 0x8000) == 0x8000;
        }

        public bool IsKeyToggled(int virtualKeyCode)
        {
            return (WindowsNativeMethods.GetKeyState(virtualKeyCode) & 0x0001) == 0x0001;
        }

        public void SetWindowDarkMode(IntPtr windowHandle, bool enabled)
        {
            if (windowHandle == IntPtr.Zero) return;
            int useImmersiveDarkMode = enabled ? 1 : 0;
            WindowsNativeMethods.DwmSetWindowAttribute(
                windowHandle,
                WindowsNativeMethods.DwmwaUseImmersiveDarkMode,
                ref useImmersiveDarkMode,
                sizeof(int));
        }
    }

    [SupportedOSPlatform("windows")]
    internal sealed class WindowsFileAssociationPlatform : IFileAssociationPlatform
    {
        public void RegisterExtensions(string programId, string programVersion, string executablePath, IEnumerable<FileExtensionInfo> extensions)
        {
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey("Software\\Classes", true))
                {
                    if (root == null) return;

                    foreach (var ext in extensions)
                    {
                        foreach (var extension in ext.Extensions)
                        {
                            using (var progId = root.CreateSubKey(programId + extension + "." + programVersion))
                            {
                                if (progId == null) continue;

                                progId.SetValue("", ext.Description);

                                using (var di = progId.CreateSubKey("DefaultIcon"))
                                {
                                    di?.SetValue("", executablePath + ",-40001");
                                }

                                using (var comm = progId.CreateSubKey("shell\\open\\command"))
                                {
                                    comm?.SetValue("", "\"" + executablePath + "\" \"%1\"");
                                }

                                progId.SetValue("AppUserModelID", programId);
                            }
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                // security exception or some such
            }
        }

        public void AssociateExtensions(string programId, string programVersion, IEnumerable<string> extensions)
        {
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey("Software\\Classes", true))
                {
                    if (root == null) return;

                    foreach (var extension in extensions)
                    {
                        using (var ext = root.CreateSubKey(extension))
                        {
                            if (ext == null) return;
                            ext.SetValue("", programId + extension + "." + programVersion);
                            ext.SetValue("PerceivedType", "Document");

                            using (var openWith = ext.CreateSubKey("OpenWithProgIds"))
                            {
                                openWith?.SetValue(programId + extension + "." + programVersion, string.Empty);
                            }
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                // security exception or some such
            }
        }

        public IEnumerable<string> GetRegisteredExtensions(string programId, string programVersion, IEnumerable<string> candidateExtensions)
        {
            var associations = new List<string>();
            try
            {
                using (var root = Registry.CurrentUser.OpenSubKey("Software\\Classes"))
                {
                    if (root == null) return Enumerable.Empty<string>();

                    foreach (var extension in candidateExtensions)
                    {
                        using (var ext = root.OpenSubKey(extension))
                        {
                            if (ext == null) continue;
                            if (Convert.ToString(ext.GetValue("")) == programId + extension + "." + programVersion)
                            {
                                associations.Add(extension);
                            }
                        }
                    }
                }
            }
            catch (UnauthorizedAccessException)
            {
                // security exception or some such
            }

            return associations;
        }
    }

    internal sealed class WindowsNativeMemoryPlatform : INativeMemoryPlatform
    {
        public void CopyMemory(IntPtr destination, IntPtr source, uint size)
        {
            if (size == 0) return;
            WindowsNativeMethods.CopyMemory(destination, source, size);
        }
    }

    internal sealed class WindowsShellProcessPlatform : IShellProcessPlatform
    {
        public (string FileName, string Arguments) BuildShellCommand(string command)
        {
            return ("cmd", $"/c {command}");
        }

        public void SchedulePostExitFileCopy(string sourceDirectory, string destinationDirectory)
        {
            var src = sourceDirectory.Replace('/', '\\').TrimEnd('\\');
            var dst = destinationDirectory.Replace('/', '\\');
            if (!dst.EndsWith("\\", StringComparison.Ordinal)) dst += "\\";

            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/C copy \"{src}\\*\" \"{dst}\""
            };
            Process.Start(startInfo);
        }

        public void SchedulePostExitFileDelete(IEnumerable<string> filePaths, int delaySeconds = 2)
        {
            var files = filePaths.Where(f => !string.IsNullOrWhiteSpace(f)).ToList();
            if (files.Count == 0) return;

            var quotedFiles = string.Join(" ", files.Select(f => $"\"{f}\""));
            var startInfo = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/C timeout {delaySeconds} & del {quotedFiles}"
            };
            Process.Start(startInfo);
        }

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
#endif
