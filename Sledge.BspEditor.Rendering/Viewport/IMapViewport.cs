using Sledge.Rendering.Viewports;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Rendering.Viewport
{
    public interface IMapViewport
    {
        bool Is2D { get; }
        bool Is3D { get; }
        public IViewport Viewport { get; }
        Sledge.Common.EditorCursor Cursor { get; set; }
        public List<IViewportEventListener> Listeners { get; }


        public T GetControl<T>() where T : class;
        public bool ReleaseInputLock(object context);
        public bool AquireInputLock(object context);
        public bool IsUnlocked(object context);
    }
}
