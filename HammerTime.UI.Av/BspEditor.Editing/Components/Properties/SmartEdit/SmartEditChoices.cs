using System;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using UI.Common.Controls;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    public class SmartEditChoices : SmartEditControl
    {
        private readonly SmartCompleteBox _comboBox;
        public SmartEditChoices()
        {
            _comboBox = new SmartCompleteBox();
            _comboBox.SelectionChanged += (sender, e) => OnValueChanged();
            Children.Add(_comboBox);
        }

        public override string PriorityHint => "H";

        public override bool SupportsType(VariableType type)
        {
            return type == VariableType.Choices;
        }

        protected override string GetName()
        {
            return OriginalName;
        }

        protected override string GetValue()
        {
            if (Property != null)
            {
                var opt = Property.Options.FirstOrDefault(x => x.Description == _comboBox.Text);
                if (opt != null) return opt.Key;
                opt = Property.Options.FirstOrDefault(x => x.Key == _comboBox.Text);
                if (opt != null) return opt.Key;
            }
            return _comboBox.Text;
        }

        private IEnumerable<Option> GetSortedOptions()
        {
            int key;
            if (Property.Options.All(x => int.TryParse(x.Key, out key)))
            {
                return Property.Options.OrderBy(x => int.Parse(x.Key));
            }
            var emptyExist = Property.Options.FirstOrDefault(x => String.IsNullOrEmpty(x.Key)) != null;
            return Property.Options.DistinctBy(x => x.Key).Where(x => x.Key != "0" || (x.Key == "0" && !emptyExist)).OrderBy(x => x.Key.ToLowerInvariant());
        }

        protected override void OnSetProperty(MapDocument document)
        {
            var items = new List<object>();
            if (Property != null)
            {
                var options = GetSortedOptions().ToList();
                foreach (var item in options.Select(x => x.DisplayText()).OfType<object>())
                {
                    items.Add(item);
                }
                _comboBox.ItemsSource = items;
                var index = options.FindIndex(x => String.Equals(x.Key, PropertyValue, StringComparison.InvariantCultureIgnoreCase));
                if (index >= 0)
                {
                    _comboBox.SelectedItem = items[index];
                    return;
                }
            }
            _comboBox.Text = PropertyValue;
        }
    }
}
