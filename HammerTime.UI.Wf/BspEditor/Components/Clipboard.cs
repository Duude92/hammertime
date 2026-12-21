using System;
using UI.BspEditor.Components;
using Sledge.BspEditor.Components;
using System.ComponentModel.Composition;
using SysClipboard = System.Windows.Forms.Clipboard;

namespace UI.BspEditor.Components
{
    [Export(typeof(IClipboard))]
    internal class Clipboard : IClipboard
    {
        public bool ContainsText() => SysClipboard.ContainsText();

        public string GetText()
        {
            return SysClipboard.GetText();
        }

        public void SetText(string contents)
        {
            SysClipboard.SetText(contents);
        }
    }
}
