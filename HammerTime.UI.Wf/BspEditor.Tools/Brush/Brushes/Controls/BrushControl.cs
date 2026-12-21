using System.Windows.Forms;
using Sledge.BspEditor.Tools.Brush.Brushes;
using Sledge.BspEditor.Tools.Brush;
using Sledge.BspEditor.Tools;
using UI.BspEditor.Tools.Brush.Brushes.Controls;
using Sledge.BspEditor.Tools.Brush.Brushes.Controls;
using static Sledge.BspEditor.Tools.Brush.Brushes.Controls.IBrushControl;

namespace UI.BspEditor.Tools.Brush.Brushes.Controls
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
