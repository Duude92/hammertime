using Sledge.BspEditor.Tools.Draggable;
using Sledge.BspEditor.Tools;
using UI.Common;
using UI.BspEditor.Tools.PathTool;
using Sledge.BspEditor.Tools.PathTool;
using UI.BspEditor.Tools.PathTool.Forms;
using Sledge.Common;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Tools.PathTool
{
    [Export(typeof(INodePropertiesDialogFactory))]
    internal class NodePropertiesDialogFactory : INodePropertiesDialogFactory
    {
        public IForm Create(PathNodeHandle handle)
        {
            return new NodeProperties(handle);
        }
    }
}
