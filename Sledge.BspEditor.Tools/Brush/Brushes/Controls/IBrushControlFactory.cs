using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.Brush.Brushes.Controls
{
    public interface IBrushControlFactory
    {
        public T Create<T>(IBrush brush, Action<T>? configure = null) where T : IBrushControl;
    }
}
