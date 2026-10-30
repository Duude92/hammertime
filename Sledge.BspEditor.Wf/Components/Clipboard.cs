using System;
using System.ComponentModel.Composition;
using SysClipboard = System.Windows.Forms.Clipboard;

namespace Sledge.BspEditor.Components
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
