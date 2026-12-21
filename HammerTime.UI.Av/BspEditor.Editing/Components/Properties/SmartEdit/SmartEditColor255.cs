using System;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.ComponentModel.Composition;
using System.Drawing;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    public class SmartEditColor255 : SmartEditControl
    {
        private readonly TextBox _textBox;
        private readonly ColorPicker _colorPicker;
        private int? intensity = null;
        public SmartEditColor255()
        {
            _textBox = new TextBox { Width = 200 };
            _textBox.TextChanged += (sender, e) => OnValueChanged();
            Children.Add(_textBox);

            _colorPicker = new ColorPicker { Width = 48, Height = 24, Margin = new Thickness(1) };
            _colorPicker.ColorChanged += (sender, e) =>
            {
                var color = _colorPicker.Color;
                float r = color.R;
                float g = color.G;
                float b = color.B;
                _textBox.Text = $"{r.ToString(CultureInfo.InvariantCulture)} {g.ToString(CultureInfo.InvariantCulture)} {b.ToString(CultureInfo.InvariantCulture)}";
                if(intensity.HasValue)
                {
                    _textBox.Text += $" {intensity.Value.ToString(CultureInfo.InvariantCulture)}";
                }
            };
            Children.Add(_colorPicker);
        }

        public override string PriorityHint => "H";

        public override bool SupportsType(VariableType type)
        {
            return type == VariableType.Color255;
        }

        protected override string GetName()
        {
            return OriginalName;
        }

        protected override string GetValue()
        {
            return _textBox.Text;
        }

        protected override void OnSetProperty(MapDocument document)
        {
            _textBox.Text = PropertyValue;


            var values = PropertyValue.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (values.Length < 3) return;

            try
            {
                byte r = byte.Parse(values[0]);
                byte g = byte.Parse(values[1]);
                byte b = byte.Parse(values[2]);
                intensity = values.Length > 3 ? int.Parse(values[3]) : null;
                Avalonia.Media.Color color = new Avalonia.Media.Color(255, r, g, b);

                _colorPicker.Color = color;
            }
            catch
            {
                return;
            }
        }
    }
}
