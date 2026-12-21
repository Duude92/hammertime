using System;
using Sledge.BspEditor.Editing;
using UI.Common.Shell.Menu;
using UI.BspEditor.Editing.Commands;
using Sledge.BspEditor.Editing.Commands;
using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Context;
using Sledge.Common.Shell.Menu;
using Sledge.Common.Translations;

namespace UI.BspEditor.Editing.Commands
{
    [AutoTranslate]
    [Export(typeof(ICommand))]
    [MenuItem("Help", "", "About", "Z")]
    [CommandID("BspEditor:Help:About")]
    public class OpenAboutWindow : ICommand
    {
        [Import("Shell", typeof(Window))] private Lazy<Window> _parent;

        public string Name { get; set; } = "About Hammertime";
        public string Details { get; set; } = "View information about this application";

        public bool IsInContext(IContext context)
        {
            return true;
        }

        public async Task Invoke(IContext context, CommandParameters parameters)
        {
            var ad = new AboutDialog();
            var owner = _parent?.Value ?? (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            if (owner != null)
            {
                await ad.ShowDialog(owner);
            }
            else
            {
                ad.Show();
            }
        }
    }
}
