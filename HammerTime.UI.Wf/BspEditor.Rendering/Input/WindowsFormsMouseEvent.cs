using System.Windows.Forms;
using Sledge.BspEditor.Rendering;
using UI.Shell.Input;
using UI.BspEditor.Rendering.Input.Wf;
using Sledge.Shell.Input;

namespace UI.BspEditor.Rendering.Input.Wf
{
    /// <summary>Adapts Windows Forms mouse events to the editor input contract.</summary>
    public sealed class WindowsFormsMouseEvent : IEditorMouseEvent
    {
        public EditorMouseButtons Button { get; }
        public int Clicks { get; }
        public int X { get; }
        public int Y { get; }
        public int Delta { get; }

        public WindowsFormsMouseEvent(MouseEventArgs e)
        {
            Button = (EditorMouseButtons)(int)e.Button;
            Clicks = e.Clicks;
            X = e.X;
            Y = e.Y;
            Delta = e.Delta;
        }
    }
}
