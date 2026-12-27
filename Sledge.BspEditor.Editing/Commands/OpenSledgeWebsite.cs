using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Sledge.Common.Platform;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Context;
using Sledge.Common.Shell.Menu;
using Sledge.Common.Translations;

namespace Sledge.BspEditor.Editing.Commands
{
    [AutoTranslate]
    [Export(typeof(ICommand))]
    [MenuItem("Help", "", "Links", "D")]
    [CommandID("BspEditor:Links:SledgeWebsite")]
    public class OpenSledgeWebsite : ICommand
    {
        public string Name { get; set; } = "Hammertime repository";
        public string Details { get; set; } = "Go to the Hammertime repository";

        public bool IsInContext(IContext context)
        {
            return true;
        }

        public async Task Invoke(IContext context, CommandParameters parameters)
        {
            PlatformServices.Shell.OpenUrl("https://github.com/Duude92/hammertime");
        }
    }
}