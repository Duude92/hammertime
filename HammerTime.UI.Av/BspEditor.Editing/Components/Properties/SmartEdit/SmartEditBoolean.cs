using System;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.ComponentModel.Composition;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    public class SmartEditBoolean : SmartEditControl
    {
        private readonly CheckBox _checkBox;
        public SmartEditBoolean()
        {
            _checkBox = new CheckBox {IsChecked = false, Content = "Enabled / Active"};
            _checkBox.IsCheckedChanged += (sender, e) => OnValueChanged();
            Children.Add(_checkBox);
        }

        public override string PriorityHint => "H";

        public override bool SupportsType(VariableType type)
        {
            return type == VariableType.Boolean;
        }

        protected override string GetName()
        {
            return OriginalName;
        }

        protected override string GetValue()
        {
            return _checkBox.IsChecked.HasValue && _checkBox.IsChecked.Value ? "Yes" : "No";
        }

        protected override void OnSetProperty(MapDocument document)
        {
            _checkBox.Content = Property.DisplayText();
            _checkBox.IsChecked = String.Equals(PropertyValue, "Yes", StringComparison.CurrentCultureIgnoreCase);
        }
    }
}
