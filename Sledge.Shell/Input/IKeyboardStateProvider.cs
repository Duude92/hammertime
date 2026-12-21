namespace Sledge.Shell.Input
{
    /// <summary>Platform-specific source for the current keyboard and mouse state.</summary>
    public interface IKeyboardStateProvider
    {
        bool Ctrl { get; }
        bool Shift { get; }
        bool Alt { get; }
        bool CapsLocked { get; }
        bool ScrollLocked { get; }
        bool NumLocked { get; }
        EditorKeyModifiers CurrentModifiers { get; }
        EditorMouseButtons MouseButtons { get; }

        bool IsKeyDown(EditorKeys key);
        bool IsKeyToggled(EditorKeys key);
    }
}
