using System;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Primitives.MapObjectData;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    public class SmartEditTargetDestination : SmartEditControl
    {
        private readonly AutoCompleteBox _comboBox;
        public SmartEditTargetDestination()
        {
            _comboBox = new AutoCompleteBox { Width = 250 };
            //_comboBox.AutoCompleteMode = AutoCompleteMode.Append;
            //_comboBox.AutoCompleteSource = AutoCompleteSource.ListItems;
            _comboBox.TextChanged += (sender, e) => OnValueChanged();
            Children.Add(_comboBox);
        }

        public override string PriorityHint => "H";

        public override bool SupportsType(VariableType type)
        {
            return type == VariableType.TargetDestination;
        }

        protected override string GetName()
        {
            return OriginalName;
        }

        protected override string GetValue()
        {
            return _comboBox.Text;
        }

        private IEnumerable<string> GetSortedTargetNames(MapDocument document)
        {
            return document.Map.Root.Find(x => x.Data.GetOne<EntityData>() != null)
                .Select(x => x.Data.GetOne<EntityData>().Get<string>("targetname"))
                .Where(x => !String.IsNullOrWhiteSpace(x))
                .Distinct()
                .OrderBy(x => x.ToLowerInvariant());
        }

        protected override void OnSetProperty(MapDocument document)
        {
            //_comboBox.Items.Clear();
            if (Property != null)
            {
                var options = GetSortedTargetNames(document).ToList();
                _comboBox.ItemsSource = options.OfType<object>();
                var index = options.FindIndex(x => String.Equals(x, PropertyValue, StringComparison.InvariantCultureIgnoreCase));
                if (index >= 0)
                {
                    _comboBox.SelectedItem = options[index];
                    return;
                }
            }
            _comboBox.Text = PropertyValue;
        }
    }
}
