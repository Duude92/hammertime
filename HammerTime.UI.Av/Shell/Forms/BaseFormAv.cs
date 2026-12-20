using Avalonia.Controls;
using UI.Shell.Registers;
using UI.Shell.Input;
using UI.Shell.Forms;
using Avalonia.Input;
using Sledge.Shell.Input;
using Sledge.Shell.Registers;

namespace UI.Shell.Forms
{
	/// <summary>
	/// A base form that any hotkey-aware form should inherit from.
	/// </summary>
	public class BaseForm : Window
    {
        public BaseForm()
        {
            //KeyPreview = true;
        }

        /// <summary>
        /// The hotkey register
        /// </summary>
        internal static HotkeyRegister HotkeyRegister { get; set; }

        /// <summary>
        /// Checks if the key shortcut is a hotkey, and consume it if required.
        /// </summary>
        protected override void OnKeyDown(KeyEventArgs args)
        {
            if (args.Handled)
            {
                base.OnKeyDown(args);
                return;
            }

            var key = AvaloniaKeyboardState.ToEditorKey(args.Key);
            var source = FocusManager?.GetFocusedElement() as Control ?? args.Source as Control;

            // Check if we shouldn't treat this as a hotkey
            if (source != null && CheckIgnoreHotkey(source, key, args.KeyModifiers))
            {
                base.OnKeyDown(args);
                return;
            }

            if (HotkeyRegister != null && HotkeyRegister.Fire(key, AvaloniaKeyboardState.ToEditorModifiers(args.KeyModifiers)))
            {
                args.Handled = true;
            }

            base.OnKeyDown(args);
        }

        protected virtual bool CheckIgnoreHotkey(Control source, EditorKeys keyData, KeyModifiers modifiers)
        {
            if (source is TextBox)
            {
                return IsTextBoxKey(keyData, modifiers);
            }
            return false;
        }

        /// <summary>
        /// Checks if the given shortcut is a shortcut that is commonly used inside textbox controls.
        /// </summary>
        /// <param name="keyData">The key</param>
        /// <param name="modifiers">The active key modifiers</param>
        /// <returns>True if this is a common textbox shortcut</returns>
        private bool IsTextBoxKey(EditorKeys keyData, KeyModifiers modifiers)
        {
            var ctrl = modifiers.HasFlag(KeyModifiers.Control);
            var shift = modifiers.HasFlag(KeyModifiers.Shift);
            var alt = modifiers.HasFlag(KeyModifiers.Alt);

            // All no-mod and shift combinations should be passed through
            if (!ctrl && !alt)
            {
                return true;
            }

            // Common commands in text boxes
            if (ctrl && !shift && !alt)
            {
                return keyData == EditorKeys.A // Select all
                       || keyData == EditorKeys.X // Cut
                       || keyData == EditorKeys.C // Copy
                       || keyData == EditorKeys.V // Paste
                       || keyData == EditorKeys.Z // Undo
                       || keyData == EditorKeys.Y; // Redo
            }

            return false;
        }
	}
}
