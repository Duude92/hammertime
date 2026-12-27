using System;

namespace Sledge.Common.Platform
{
    /// <summary>
    /// Abstracts OS-specific native window, cursor, scrolling, keyboard state, and chrome operations.
    /// </summary>
    public interface INativeWindowPlatform
    {
        /// <summary>
        /// Configures whether a native child/host window passes pointer hit-testing through to its parent.
        /// </summary>
        void SetHitTestTransparent(IntPtr windowHandle, bool transparent);

        /// <summary>
        /// Confines the OS cursor to the client area of the specified native window, inset by <paramref name="inset"/> pixels.
        /// </summary>
        void ClipCursorToWindow(IntPtr windowHandle, int inset = 2);

        /// <summary>
        /// Releases any active OS cursor confinement.
        /// </summary>
        void ReleaseCursorClip();

        /// <summary>
        /// Moves the OS cursor to the specified screen coordinates.
        /// </summary>
        bool SetCursorPosition(int screenX, int screenY);

        /// <summary>
        /// Gets the horizontal and vertical scroll positions for a native scrollable control.
        /// </summary>
        (int X, int Y) GetScrollPosition(IntPtr windowHandle);

        /// <summary>
        /// Sets the horizontal and vertical scroll positions for a native scrollable control.
        /// </summary>
        void SetScrollPosition(IntPtr windowHandle, int x, int y);

        /// <summary>
        /// Queries whether the key matching a virtual-key code is currently pressed.
        /// </summary>
        bool IsKeyDown(int virtualKeyCode);

        /// <summary>
        /// Queries whether the key matching a virtual-key code is currently toggled (e.g. Caps/Num/Scroll Lock).
        /// </summary>
        bool IsKeyToggled(int virtualKeyCode);

        /// <summary>
        /// Requests native dark or light window chrome (such as titlebar theming) for a top-level window.
        /// </summary>
        void SetWindowDarkMode(IntPtr windowHandle, bool enabled);
    }
}
