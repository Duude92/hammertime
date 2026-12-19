using Avalonia.Controls;
using UI.BspEditor.Components;
using Sledge.BspEditor.Components;
using System;
using System.ComponentModel.Composition;


namespace UI.BspEditor.Components
{
    [Export(typeof(IClipboard))]
    internal class Clipboard : IClipboard
    {
        [Import("Shell")] private Window _shell;
        public bool ContainsText() => true;

        public string GetText()
        {
            return _shell.Clipboard.GetTextAsync().Result;
        }

        public void SetText(string contents)
        {
            _shell.Clipboard.SetTextAsync(contents).GetAwaiter().GetResult();
        }
    }
}
