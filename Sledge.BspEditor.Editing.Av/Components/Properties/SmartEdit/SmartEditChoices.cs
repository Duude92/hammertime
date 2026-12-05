using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;

namespace Sledge.BspEditor.Editing.Components.Properties.SmartEdit
{
    [Export(typeof(IObjectPropertyEditor))]
    public class SmartEditChoices : SmartEditControl
    {
        private readonly AutoCompleteBox _comboBox;
        public SmartEditChoices()
        {
            _comboBox = new AutoCompleteBox { Width = 250 };
            var btn = new Button
            {
                Content = "▿",
                Margin = new Thickness(0),
                Padding = new Thickness(0),
                BorderThickness = new Thickness(0),
                Focusable = false,
                HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
                MinWidth = 0,
                MinHeight = 0,
                Cursor = new Avalonia.Input.Cursor(Avalonia.Input.StandardCursorType.Arrow)
            };
            btn.SizeChanged += (_, e) =>
            {
                var size = e.NewSize.Height;
                if (size > 0 && Math.Abs(btn.Bounds.Width - size) > 0.5)
                {
                    btn.Width = size;
                }
            };
            _comboBox.InnerRightContent = btn;
            btn.Click += (sender, e) =>
            {
                _comboBox.ItemFilter = (search, item) => true;
                _comboBox.IsDropDownOpen = !_comboBox.IsDropDownOpen;
                _comboBox.Focus();
            };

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
