using Avalonia.Controls;
using Avalonia.Input;
using Sledge.Shell.Input;
using Sledge.Shell.Registers;

namespace Sledge.Shell.Forms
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
            var key = AvaloniaKeyboardState.ToEditorKey(args.Key);
            // Check if we shouldn't treat this as a hotkey
            if(CheckIgnoreHotkey(this, key))
            {
                base.OnKeyDown(args);
                return;
            }
            //if (source != null && CheckIgnoreHotkey(this, key))
            //{
            //    return base.ProcessCmdKey(ref msg, keyData);
            //}

            // Intentional non-short-circuiting | rather than ||
            if (HotkeyRegister != null ) HotkeyRegister.Fire(key);
        }

        protected virtual bool CheckIgnoreHotkey(Control source, EditorKeys keyData)
        {
            if (source is TextBox /*|| source is RichTextBox*/)
            {
                return IsTextBoxKey(keyData);
            }
            return false;
        }

        /// <summary>
        /// Checks if the given shortcut is a shortcut that is commonly used inside textbox controls.
        /// </summary>
        /// <param name="keyData">The shortcut</param>
        /// <returns>True if this is a common textbox shortcut</returns>
        private bool IsTextBoxKey(EditorKeys keyData)
        {
            var ctrl = keyData.HasFlag(EditorKeys.ControlKey);
            var shift = keyData.HasFlag(EditorKeys.ShiftKey);
            //var alt = keyData.HasFlag(EditorKeys.Alt);
            var alt = keyData.HasFlag(EditorKeys.Menu);

            // All no-mod and shift combinations should be passed through
            if (!ctrl && !alt)
            {
                return true;
            }

            // Common commands in text boxes
            if (ctrl && !shift && !alt)
            {
                return keyData.HasFlag(EditorKeys.A) // Select all
                       || keyData.HasFlag(EditorKeys.X) // Cut
                       || keyData.HasFlag(EditorKeys.C) // Copy
                       || keyData.HasFlag(EditorKeys.V) // Paste
                       || keyData.HasFlag(EditorKeys.Z) // Undo
                       || keyData.HasFlag(EditorKeys.Y); // Redo
            }

            return false;
        }
	}
}
