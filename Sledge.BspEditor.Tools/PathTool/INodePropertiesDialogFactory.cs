using Sledge.BspEditor.Tools.Draggable;
using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.PathTool
{
    public interface INodePropertiesDialogFactory
    {
        IForm Create(PathNodeHandle handle);
    }
}
