using System;
using UI.BspEditor.IMessageBox;
using Sledge.BspEditor.IMessageBox;
using EditorMessageBoxButtons = Sledge.BspEditor.IMessageBox.MessageBoxButtons;
using EditorMessageBoxIcon = Sledge.BspEditor.IMessageBox.MessageBoxIcon;
using AvaloniaMessageBoxButtons = MsBox.Avalonia.Enums.ButtonEnum;
using AvaloniaMessageBoxIcon = MsBox.Avalonia.Enums.Icon;

namespace UI.BspEditor.IMessageBox
{
    internal static class AvaloniaMessageBoxEnumConverter
    {
        public static AvaloniaMessageBoxButtons ToAvalonia(EditorMessageBoxButtons buttons)
        {
            return buttons switch
            {
                EditorMessageBoxButtons.OK => AvaloniaMessageBoxButtons.Ok,
                EditorMessageBoxButtons.OKCancel => AvaloniaMessageBoxButtons.OkCancel,
                EditorMessageBoxButtons.YesNo => AvaloniaMessageBoxButtons.YesNo,
                EditorMessageBoxButtons.YesNoCancel => AvaloniaMessageBoxButtons.YesNoCancel,
                _ => throw new ArgumentOutOfRangeException(nameof(buttons), buttons, "Unsupported message box buttons.")
            };
        }

        public static AvaloniaMessageBoxIcon ToAvalonia(EditorMessageBoxIcon icon)
        {
            return icon switch
            {
                EditorMessageBoxIcon.None => AvaloniaMessageBoxIcon.None,
                EditorMessageBoxIcon.Error => AvaloniaMessageBoxIcon.Error,
                EditorMessageBoxIcon.Question => AvaloniaMessageBoxIcon.Question,
                EditorMessageBoxIcon.Warning => AvaloniaMessageBoxIcon.Warning,
                EditorMessageBoxIcon.Information => AvaloniaMessageBoxIcon.Info,
                _ => throw new ArgumentOutOfRangeException(nameof(icon), icon, "Unsupported message box icon.")
            };
        }
    }
}
