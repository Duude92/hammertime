namespace Sledge.Shell.Input
{
    /// <summary>Common keyboard event data supplied by a UI implementation.</summary>
    public interface IEditorKeyboardEvent
    {
        EditorKeyModifiers Modifiers { get; }
        bool Control { get; }
        bool Shift { get; }
        bool Alt { get; }
        EditorKeys KeyCode { get; }
        int KeyValue { get; }
        char KeyChar { get; }
    }
}
