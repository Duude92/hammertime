using System;
using UI.BspEditor.IMessageBox;
using Sledge.BspEditor.IMessageBox;
using EditorMessageBoxButtons = Sledge.BspEditor.IMessageBox.MessageBoxButtons;
using EditorMessageBoxIcon = Sledge.BspEditor.IMessageBox.MessageBoxIcon;
using WinFormsMessageBoxButtons = System.Windows.Forms.MessageBoxButtons;
using WinFormsMessageBoxIcon = System.Windows.Forms.MessageBoxIcon;

namespace UI.BspEditor.IMessageBox
{
    internal static class WinFormsMessageBoxEnumConverter
    {
        public static WinFormsMessageBoxButtons ToWinForms(EditorMessageBoxButtons buttons)
        {
            return buttons switch
            {
                EditorMessageBoxButtons.OK => WinFormsMessageBoxButtons.OK,
                EditorMessageBoxButtons.OKCancel => WinFormsMessageBoxButtons.OKCancel,
                EditorMessageBoxButtons.YesNo => WinFormsMessageBoxButtons.YesNo,
                EditorMessageBoxButtons.YesNoCancel => WinFormsMessageBoxButtons.YesNoCancel,
                _ => throw new ArgumentOutOfRangeException(nameof(buttons), buttons, "Unsupported message box buttons.")
            };
        }

        public static WinFormsMessageBoxIcon ToWinForms(EditorMessageBoxIcon icon)
        {
            return icon switch
            {
                EditorMessageBoxIcon.None => WinFormsMessageBoxIcon.None,
                EditorMessageBoxIcon.Error => WinFormsMessageBoxIcon.Error,
                EditorMessageBoxIcon.Question => WinFormsMessageBoxIcon.Question,
                EditorMessageBoxIcon.Warning => WinFormsMessageBoxIcon.Warning,
                EditorMessageBoxIcon.Information => WinFormsMessageBoxIcon.Information,
                _ => throw new ArgumentOutOfRangeException(nameof(icon), icon, "Unsupported message box icon.")
            };
        }
    }
}
