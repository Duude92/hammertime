using System;
using System.Windows.Forms;

namespace Sledge.BspEditor.Rendering.Viewport
{
    public interface IMenuBuilder
    {
        public IMapViewport Viewport { get; }
        public ViewportEvent Event { get; }
        public bool Intercepted { get; set; }


        public void Clear();
        public object AddCallback(string description, Action callback);
        public object AddCommand(string commandId, object parameters = null);
        public object AddSeparator();
        public void Add(params object[] items);
        public object AddGroup(string description);
        public object CreateCommandItem(string commandId, object parameters = null);


    }
}
