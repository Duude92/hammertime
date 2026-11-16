using Sledge.BspEditor.Rendering.Viewport;
using Sledge.Rendering.Cameras;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.SelectTool
{
    public interface ISelectToolMenuBuilder
    {
        void Build(IMenuBuilder b, ICamera camera);
    }
}
