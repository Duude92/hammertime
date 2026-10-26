using System.Windows.Forms;
using static Sledge.BspEditor.Tools.Brush.Brushes.Controls.IBrushControl;

namespace Sledge.BspEditor.Tools.Brush.Brushes.Controls
{
    public abstract class BrushControl :UserControl, IBrushControl
    {

        public event ValuesChangedEventHandler ValuesChanged;

        protected virtual void OnValuesChanged(IBrush brush)
        {
            ValuesChanged?.Invoke(this, brush);
        }

        protected readonly IBrush Brush;

        private BrushControl()
        {
        }

        protected BrushControl(IBrush brush)
        {
            Brush = brush;
        }
    }
}
