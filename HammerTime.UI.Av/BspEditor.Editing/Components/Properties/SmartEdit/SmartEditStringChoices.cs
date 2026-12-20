using System;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
	[Export(typeof(IObjectPropertyEditor))]
	public class SmartEditStringChoices : SmartEditControl
	{
		private readonly AutoCompleteBox _comboBox;
		public SmartEditStringChoices()
		{
			_comboBox = new AutoCompleteBox
			{
				Width = 250,
				FilterMode = AutoCompleteFilterMode.Contains,
				MinimumPrefixLength = 0
			};
			_comboBox.TextChanged += (sender, e) => OnValueChanged();
			Children.Add(_comboBox);
		}

		public override string PriorityHint => "H";

		public override bool SupportsType(VariableType type)
		{
			return type == VariableType.StringChoices;
		}

		protected override string GetName()
		{
			return OriginalName;
		}

		protected override string GetValue()
		{
			return _comboBox.Text ?? "";
		}

		private IEnumerable<Option> GetSortedOptions()
		{
			int key;
			if (Property.Options.All(x => int.TryParse(x.Key, out key)))
			{
				return Property.Options.OrderBy(x => int.Parse(x.Key));
			}
			return Property.Options.OrderBy(x => x.Key.ToLowerInvariant());
		}

		protected override void OnSetProperty(MapDocument document)
		{
			if (Property != null)
			{
				var options = GetSortedOptions().ToList();
				var displayItems = options.Select(x => x.DisplayText()).ToList();
				_comboBox.ItemsSource = displayItems;
				var index = options.FindIndex(x => String.Equals(x.Key, PropertyValue, StringComparison.InvariantCultureIgnoreCase));
				if (index >= 0)
				{
					_comboBox.SelectedItem = displayItems[index];
					return;
				}
			}
			else
			{
				_comboBox.ItemsSource = null;
			}
			_comboBox.Text = PropertyValue;
		}
	}
}
