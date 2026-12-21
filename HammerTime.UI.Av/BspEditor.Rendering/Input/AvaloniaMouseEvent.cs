using Avalonia.Input;
using Sledge.BspEditor.Rendering;
using UI.Shell.Input;
using UI.BspEditor.Rendering.Viewport;
using UI.BspEditor.Rendering.Input;
using Sledge.BspEditor.Rendering.Viewport;
using Sledge.Shell.Input;

namespace UI.BspEditor.Rendering.Input
{
    /// <summary>Adapts Windows Forms mouse events to the editor input contract.</summary>
    public sealed class AvaloniaMouseEvent : IEditorMouseEvent
    {
        public EditorMouseButtons Button { get; }
        public int Clicks { get; }
        public int X { get; }
        public int Y { get; }
        public int Delta { get; }

        public AvaloniaMouseEvent(MapViewport sender, PointerEventArgs e)
        {
            var position = e.GetPosition(sender.Control);
            var clicks = 0;
            var delta = 0;
            var buttons = EditorMouseButtons.None;
            if (e is PointerPressedEventArgs e1)
            {
                buttons = e.Properties.IsLeftButtonPressed ? EditorMouseButtons.Left : e.Properties.IsRightButtonPressed ? EditorMouseButtons.Right : e.Properties.IsMiddleButtonPressed ? EditorMouseButtons.Middle : EditorMouseButtons.None;
                clicks = e1.ClickCount;
            }
            else if (e is PointerReleasedEventArgs e2)
            {
                buttons = e.Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased ? EditorMouseButtons.Left :
                            e.Properties.PointerUpdateKind == PointerUpdateKind.RightButtonReleased ? EditorMouseButtons.Right :
                            e.Properties.PointerUpdateKind == PointerUpdateKind.MiddleButtonReleased ? EditorMouseButtons.Middle : EditorMouseButtons.None;
            }
            else
            {
                buttons = e.Properties.IsLeftButtonPressed ? EditorMouseButtons.Left : e.Properties.IsRightButtonPressed ? EditorMouseButtons.Right : e.Properties.IsMiddleButtonPressed ? EditorMouseButtons.Middle : EditorMouseButtons.None;
            }
            if (e is PointerWheelEventArgs wheel)
            {
                delta = (int)wheel.Delta.Y;
            }
            Button = buttons;
            Clicks = clicks;
            X = (int)position.X;
            Y = (int)position.Y;
            Delta = delta;
        }
    }
}
