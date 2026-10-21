using Sledge.BspEditor.Components;
using Sledge.Common.Shell.Hotkeys;
using Sledge.Rendering.Cameras;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Rendering.Viewport
{
    public interface IViewportMapDocumentControl: IMapDocumentControl, IHotkeyFilter
    {
        public ICamera Camera { get; set; }
    }
}
