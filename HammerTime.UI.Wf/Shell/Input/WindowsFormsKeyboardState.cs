using Sledge.Common.Platform;
using UI.Shell.Input;
using Sledge.Shell.Input;
using System.Windows.Forms;

namespace UI.Shell.Input
{
    /// <summary>
    /// Performs polling on the current keyboard state.
    /// </summary>
    /// Most of this is adapted from:
    /// http://www.switchonthecode.com/tutorials/winforms-accessing-mouse-and-keyboard-state
    public sealed class WindowsFormsKeyboardState : IKeyboardStateProvider
    {
        public EditorKeyModifiers CurrentModifiers => ToEditorModifiers(Control.ModifierKeys);
        public EditorMouseButtons MouseButtons => (EditorMouseButtons)(int)Control.MouseButtons;
        public bool Ctrl => IsModifierKeyDown(Keys.Control);
        public bool Shift => IsModifierKeyDown(Keys.Shift);
        public bool Alt => IsModifierKeyDown(Keys.Alt);
        public bool CapsLocked => IsKeyToggled(EditorKeys.CapsLock);
        public bool ScrollLocked => IsKeyToggled(EditorKeys.Scroll);
        public bool NumLocked => IsKeyToggled(EditorKeys.NumLock);

        private static bool IsModifierKeyDown(Keys k)
        {
            return (Control.ModifierKeys & k) == k;
        }

        public bool IsKeyDown(EditorKeys key)
        {
            return PlatformServices.Window.IsKeyDown((int)key);
        }

        public bool IsKeyToggled(EditorKeys key)
        {
            return PlatformServices.Window.IsKeyToggled((int)key);
        }

        public static EditorKeys ToEditorKey(Keys key)
        {
            return (EditorKeys)((int)key & (int)Keys.KeyCode);
        }

        public static EditorKeyModifiers ToEditorModifiers(Keys keyData)
        {
            var modifiers = EditorKeyModifiers.None;
            if (keyData.HasFlag(Keys.Control)) modifiers |= EditorKeyModifiers.Control;
            if (keyData.HasFlag(Keys.Alt)) modifiers |= EditorKeyModifiers.Alt;
            if (keyData.HasFlag(Keys.Shift)) modifiers |= EditorKeyModifiers.Shift;
            return modifiers;
        }
    }
}
