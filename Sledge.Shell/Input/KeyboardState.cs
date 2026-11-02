using System;
using System.Collections.Generic;
using System.Linq;

namespace Sledge.Shell.Input
{
    /// <summary>Platform-neutral access to the active UI's keyboard and mouse state.</summary>
    public static class KeyboardState
    {
        private sealed class EmptyProvider : IKeyboardStateProvider
        {
            public bool Ctrl => false;
            public bool Shift => false;
            public bool Alt => false;
            public bool CapsLocked => false;
            public bool ScrollLocked => false;
            public bool NumLocked => false;
            public EditorKeyModifiers CurrentModifiers => EditorKeyModifiers.None;
            public EditorMouseButtons MouseButtons => EditorMouseButtons.None;
            public bool IsKeyDown(EditorKeys key) => false;
            public bool IsKeyToggled(EditorKeys key) => false;
        }

        private static readonly IKeyboardStateProvider Empty = new EmptyProvider();
        private static IKeyboardStateProvider _provider = Empty;

        public static IKeyboardStateProvider Provider
        {
            get => _provider;
            set => _provider = value ?? Empty;
        }

        public static bool Ctrl => Provider.Ctrl;
        public static bool Shift => Provider.Shift;
        public static bool Alt => Provider.Alt;
        public static bool CapsLocked => Provider.CapsLocked;
        public static bool ScrollLocked => Provider.ScrollLocked;
        public static bool NumLocked => Provider.NumLocked;
        public static EditorKeyModifiers CurrentModifiers => Provider.CurrentModifiers;
        public static EditorMouseButtons MouseButtons => Provider.MouseButtons;

        public static bool IsKeyDown(EditorKeys key) => Provider.IsKeyDown(key);
        public static bool IsAnyKeyDown(params EditorKeys[] keys) => keys.Any(IsKeyDown);
        public static bool IsKeyToggled(EditorKeys key) => Provider.IsKeyToggled(key);

        public static string KeysToString(EditorKeys key, EditorKeyModifiers modifiers = EditorKeyModifiers.None)
        {
            if (key == EditorKeys.None) return string.Empty;

            var name = key.ToString();
            if (KeyNames.TryGetValue(name, out var replacement)) name = replacement;

            // Modifier order: Ctrl+Alt+Shift+Key
            return (modifiers.HasFlag(EditorKeyModifiers.Control) ? "Ctrl+" : string.Empty)
                   + (modifiers.HasFlag(EditorKeyModifiers.Alt) ? "Alt+" : string.Empty)
                   + (modifiers.HasFlag(EditorKeyModifiers.Shift) ? "Shift+" : string.Empty)
                   + name;
        }

        private static readonly Dictionary<string, string> KeyNames = new Dictionary<string, string>
        {
            ["Add"] = "+", ["Oemplus"] = "+", ["Subtract"] = "-", ["OemMinus"] = "-",
            ["Separator"] = "-", ["Decimal"] = ".", ["OemPeriod"] = ".", ["Divide"] = "/",
            ["OemQuestion"] = "/", ["Multiply"] = "*", ["OemBackslash"] = "\\", ["Oem5"] = "\\",
            ["OemCloseBrackets"] = "]", ["Oem6"] = "]", ["OemOpenBrackets"] = "[", ["OemPipe"] = "|",
            ["OemQuotes"] = "'", ["Oem7"] = "'", ["OemSemicolon"] = ";", ["Oem1"] = ";",
            ["Oemcomma"] = ",", ["Oemtilde"] = "`", ["Back"] = "Backspace", ["Return"] = "Enter",
            ["Next"] = "PageDown", ["Prior"] = "PageUp", ["D0"] = "0", ["D1"] = "1", ["D2"] = "2",
            ["D3"] = "3", ["D4"] = "4", ["D5"] = "5", ["D6"] = "6", ["D7"] = "7", ["D8"] = "8",
            ["D9"] = "9", ["Delete"] = "Del"
        };
    }
}
