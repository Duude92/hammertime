using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;

namespace Sledge.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    public class SmartEditChoices : SmartEditControl
    {
        private readonly ComboBox _comboBox;
        public SmartEditChoices()
        {
            _comboBox = new ComboBox { Width = 250 };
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
            throw new NotImplementedException("GetValue is not implemented for SmartEditChoices. Use GetValueFromControl instead.");
            //if (Property != null)
            //{
            //    var opt = Property.Options.FirstOrDefault(x => x.Description == _comboBox.Text);
            //    if (opt != null) return opt.Key;
            //    opt = Property.Options.FirstOrDefault(x => x.Key == _comboBox.Text);
            //    if (opt != null) return opt.Key;
            //}
            //return _comboBox.Text;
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
            _comboBox.Items.Clear();
            if (Property != null)
            {
                var options = GetSortedOptions().ToList();
                //_comboBox.Items.AddRange(options.Select(x => x.DisplayText()).OfType<object>().ToArray());
                foreach (var item in options.Select(x => x.DisplayText()).OfType<object>())
                {
                    _comboBox.Items.Add(item);
                }
                var index = options.FindIndex(x => String.Equals(x.Key, PropertyValue, StringComparison.InvariantCultureIgnoreCase));
                if (index >= 0)
                {
                    _comboBox.SelectedIndex = index;
                    return;
                }
            }
            throw new NotImplementedException("OnSetProperty is not implemented for SmartEditChoices. Use OnSetPropertyFromControl instead.");
            //_comboBox.Text = PropertyValue;
        }
    }
}