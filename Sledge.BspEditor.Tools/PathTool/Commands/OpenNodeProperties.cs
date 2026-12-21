using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Tools.Draggable;
using Sledge.Common;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Context;
using Sledge.Common.Translations;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.PathTool.Commands
{
    [AutoTranslate]
    [Export(typeof(ICommand))]
    [CommandID("BspEditor:NodeProperties")]
    internal class OpenNodeProperties : ICommand
    {
        public string Name => "Node properties";

        public string Details => "Open chosen Node properties";
        [Import] private INodePropertiesDialogFactory _dialogFactory;

        public async Task Invoke(IContext context, CommandParameters parameters)
        {
            var nodeHandle = parameters.Get<IEnumerable<PathNodeHandle>>("SyncRoot").FirstOrDefault();
            if (nodeHandle == null) return;

            var dialog = _dialogFactory.Create(nodeHandle);
            await dialog.ShowDialogAsync();
        }

        public bool IsInContext(IContext context)
        {
            return context.TryGet("ActiveDocument", out MapDocument _);
        }
    }
}
