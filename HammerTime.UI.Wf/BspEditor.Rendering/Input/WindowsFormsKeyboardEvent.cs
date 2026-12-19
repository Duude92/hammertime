using System.Windows.Forms;
using Sledge.BspEditor.Rendering;
using UI.Shell.Input;
using UI.BspEditor.Rendering.Input.Wf;
using Sledge.Shell.Input;

namespace UI.BspEditor.Rendering.Input.Wf
{
    /// <summary>Adapts Windows Forms keyboard events to the editor input contract.</summary>
    public sealed class WindowsFormsKeyboardEvent : IEditorKeyboardEvent
    {
        public EditorKeyModifiers Modifiers { get; }
        public bool Control { get; }
        public bool Shift { get; }
        public bool Alt { get; }
        public EditorKeys KeyCode { get; }
        public int KeyValue { get; }
        public char KeyChar { get; }

        public WindowsFormsKeyboardEvent(KeyEventArgs e)
        {
            Modifiers = (e.Control ? EditorKeyModifiers.Control : EditorKeyModifiers.None)
                | (e.Shift ? EditorKeyModifiers.Shift : EditorKeyModifiers.None)
                | (e.Alt ? EditorKeyModifiers.Alt : EditorKeyModifiers.None);
            Control = e.Control;
            Shift = e.Shift;
            Alt = e.Alt;
            KeyCode = (EditorKeys)(int)e.KeyCode;
            KeyValue = e.KeyValue;
        }

        public WindowsFormsKeyboardEvent(KeyPressEventArgs e)
        {
            KeyChar = e.KeyChar;
        }
    }
}
