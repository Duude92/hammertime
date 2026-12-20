using Avalonia.Input;
using Sledge.BspEditor.Rendering;
using UI.Shell.Input;
using UI.BspEditor.Rendering.Input;
using Sledge.Shell.Input;
using System.Linq;

namespace UI.BspEditor.Rendering.Input
{
    /// <summary>Adapts Windows Forms keyboard events to the editor input contract.</summary>
    public sealed class AvaloniaKeyboardEvent : IEditorKeyboardEvent
    {
        public EditorKeyModifiers Modifiers { get; }
        public bool Control { get; }
        public bool Shift { get; }
        public bool Alt { get; }
        public EditorKeys KeyCode { get; }
        public int KeyValue { get; }
        public char KeyChar { get; }

        public AvaloniaKeyboardEvent(KeyEventArgs e)
        {

            KeyChar = e.KeySymbol?.FirstOrDefault() ?? '\0';
            Control = e.KeyModifiers.HasFlag(KeyModifiers.Control);
            Shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);
            Alt = e.KeyModifiers.HasFlag(KeyModifiers.Alt);
            KeyCode = AvaloniaKeyboardState.ToEditorKey(e.Key);
            KeyValue = (int)KeyCode;


            Modifiers = (Control ? EditorKeyModifiers.Control : EditorKeyModifiers.None)
                | (Shift ? EditorKeyModifiers.Shift : EditorKeyModifiers.None)
                | (Alt ? EditorKeyModifiers.Alt : EditorKeyModifiers.None);
     
        }

        //public AvaloniaKeyboardEvent(KeyPressEventArgs e)
        //{
        //    KeyChar = e.KeyChar;
        //}
    }
}
