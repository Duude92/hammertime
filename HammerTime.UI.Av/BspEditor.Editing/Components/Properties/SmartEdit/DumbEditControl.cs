using System.ComponentModel.Composition;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.Drawing;
using Avalonia.Controls;
using Avalonia.Layout;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    [Export("Default", typeof(IObjectPropertyEditor))]
    public class DumbEditControl : SmartEditControl
    {
        private readonly TextBox _keyBox;
        private readonly TextBox _textBox;
        private Avalonia.Controls.Controls Controls => this.Children;

        public DumbEditControl()
        {
            _keyBox = new TextBox { Width = 200 };
            _textBox = new TextBox { Width = 200 };

            _keyBox.TextChanged += (sender, e) => OnNameChanged();
            _textBox.TextChanged += (sender, e) => OnValueChanged();

            Controls.Add(new Label { Content = "Key", /*AutoSize = false,*/ Height = 18, Width = 50, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom });
            Controls.Add(_keyBox);
            Controls.Add(new Label { Content = "Value", /*AutoSize = false,*/ Height = 18, Width = 50, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom });
            Controls.Add(_textBox);
        }

        public override string PriorityHint => "Y";

        public override bool SupportsType(VariableType type)
        {
            return true;
        }

        protected override string GetName()
        {
            return _keyBox.Text;
        }

        protected override string GetValue()
        {
            return _textBox.Text;
        }

        protected override void OnSetProperty(MapDocument document)
        {
            _keyBox.Text = PropertyName;
            _textBox.Text = PropertyValue;
        }
    }
}
