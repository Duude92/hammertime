using System;
using Sledge.BspEditor.Tools.Brush.Brushes;
using Sledge.BspEditor.Tools.Brush;
using Sledge.BspEditor.Tools;
using UI.BspEditor.Tools.Brush.Brushes.Controls;
using Sledge.BspEditor.Tools.Brush.Brushes.Controls;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Tools.Brush.Brushes.Controls
{
    [Export(typeof(IBrushControlFactory))]
    internal class BrushControlFactory : IBrushControlFactory
    {
        public T Create<T>(IBrush brush, Action<T> configure = null) where T : IBrushControl
        {
            switch(typeof(T))
            {
                case Type t when t == typeof(IBooleanControl):
                    var booleanControl = new BooleanControl(brush);
                    configure?.Invoke((T)(IBrushControl)booleanControl);
                    return (T)(IBrushControl)booleanControl;
                case Type t when t == typeof(FontChooserControl):
                    var fontChooserControl = new FontChooserControl(brush);
                    configure?.Invoke((T)(IBrushControl)fontChooserControl);
                    return (T)(IBrushControl)fontChooserControl;
                case Type t when t == typeof(INumericControl):
                    var numericControl = new NumericControl(brush);
                    configure?.Invoke((T)(IBrushControl)numericControl);
                    return (T)(IBrushControl)numericControl;
                case Type t when t == typeof(TextControl):
                    var textControl = new TextControl(brush);
                    configure?.Invoke((T)(IBrushControl)textControl);
                    return (T)(IBrushControl)textControl;
                default:
                    throw new ArgumentException($"Unsupported control type: {typeof(T).Name}");
            }
        }
    }
}
