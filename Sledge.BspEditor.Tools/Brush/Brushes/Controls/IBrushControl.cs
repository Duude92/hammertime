namespace Sledge.BspEditor.Tools.Brush.Brushes.Controls
{
    public interface IBrushControl
    {
        public delegate void ValuesChangedEventHandler(object sender, IBrush brush);
        

        public event ValuesChangedEventHandler ValuesChanged;

    }
}
