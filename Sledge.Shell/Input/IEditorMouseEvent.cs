namespace Sledge.Shell.Input
{
    /// <summary>Common mouse event data supplied by a UI implementation.</summary>
    public interface IEditorMouseEvent
    {
        EditorMouseButtons Button { get; }
        int Clicks { get; }
        int X { get; }
        int Y { get; }
        int Delta { get; }
    }
}
