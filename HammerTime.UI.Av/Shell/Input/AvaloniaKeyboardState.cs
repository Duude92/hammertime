using System;
using UI.Shell.Input;
using Sledge.Shell.Input;
using System.Collections.Generic;
using Avalonia.Input;

namespace UI.Shell.Input
{
    /// <summary>Keyboard state provider for Avalonia input events.</summary>
    public sealed class AvaloniaKeyboardState : IKeyboardStateProvider
    {
        private readonly List<EditorKeys> _currentKeys = new List<EditorKeys>();

        public EditorKeyModifiers CurrentModifiers { get; private set; }
        public EditorMouseButtons MouseButtons { get; set; }
        public bool Ctrl => CurrentModifiers.HasFlag(EditorKeyModifiers.Control);
        public bool Shift => CurrentModifiers.HasFlag(EditorKeyModifiers.Shift);
        public bool Alt => CurrentModifiers.HasFlag(EditorKeyModifiers.Alt);
        public bool CapsLocked => IsKeyToggled(EditorKeys.CapsLock);
        public bool ScrollLocked => IsKeyToggled(EditorKeys.Scroll);
        public bool NumLocked => IsKeyToggled(EditorKeys.NumLock);

        public void KeyDown(Key key, KeyModifiers modifiers)
        {
            CurrentModifiers = ToEditorModifiers(modifiers);
            var editorKey = ToEditorKey(key);
            if (!_currentKeys.Contains(editorKey)) _currentKeys.Add(editorKey);
        }

        public void KeyUp(Key key, KeyModifiers modifiers)
        {
            CurrentModifiers = ToEditorModifiers(modifiers);
            _currentKeys.Remove(ToEditorKey(key));
        }

        public void UpdateModifiers(KeyModifiers modifiers)
        {
            CurrentModifiers = ToEditorModifiers(modifiers);
            if (!Ctrl) _currentKeys.Remove(EditorKeys.ControlKey);
            if (!Shift) _currentKeys.Remove(EditorKeys.ShiftKey);
            if (!Alt) _currentKeys.Remove(EditorKeys.Menu);
        }

        public void Clear()
        {
            CurrentModifiers = EditorKeyModifiers.None;
            MouseButtons = EditorMouseButtons.None;
            _currentKeys.Clear();
        }

        public bool IsKeyDown(EditorKeys key) => _currentKeys.Contains(key);
        public bool IsKeyToggled(EditorKeys key) => _currentKeys.Contains(key);

        public static EditorKeys ToEditorKey(Key key)
        {
            switch (key)
            {
                case Key.LeftShift:
                case Key.RightShift: return EditorKeys.ShiftKey;
                case Key.LeftCtrl:
                case Key.RightCtrl: return EditorKeys.ControlKey;
                case Key.LeftAlt:
                case Key.RightAlt: return EditorKeys.Menu;
                case Key.Return: return EditorKeys.Enter;
                case Key.OemOpenBrackets: return EditorKeys.OemOpenBrackets;
                case Key.OemCloseBrackets: return EditorKeys.Oem6;
            }

            return Enum.TryParse(key.ToString(), true, out EditorKeys editorKey)
                ? editorKey
                : (EditorKeys)(int)key;
        }

        public static EditorKeyModifiers ToEditorModifiers(KeyModifiers modifiers)
        {
            var result = EditorKeyModifiers.None;
            if (modifiers.HasFlag(KeyModifiers.Control)) result |= EditorKeyModifiers.Control;
            if (modifiers.HasFlag(KeyModifiers.Shift)) result |= EditorKeyModifiers.Shift;
            if (modifiers.HasFlag(KeyModifiers.Alt)) result |= EditorKeyModifiers.Alt;
            return result;
        }
    }
}
