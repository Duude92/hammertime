using System.ComponentModel.Composition;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties.SmartEdit;
using Avalonia.Controls;
using Sledge.BspEditor.Documents;
using Sledge.DataStructures.GameData;
using LayoutGrid = Avalonia.Controls.Grid;

namespace UI.BspEditor.Editing.Components.Properties.SmartEdit
{
	[Export(typeof(IObjectPropertyEditor))]
	public class SmartEditVector3 : SmartEditControl
	{
		private readonly NumericUpDown _xField;
		private readonly NumericUpDown _yField;
		private readonly NumericUpDown _zField;
		public SmartEditVector3()
		{
			var grid = new LayoutGrid
            {
				ColumnDefinitions = new ColumnDefinitions("*,*,*"),
				ColumnSpacing = 4
			};

			_xField = new NumericUpDown { Minimum = -131072, Maximum = 131072, Increment = 0.25M, FormatString = "0.##" };
			_yField = new NumericUpDown { Minimum = -131072, Maximum = 131072, Increment = 0.25M, FormatString = "0.##" };
			_zField = new NumericUpDown { Minimum = -131072, Maximum = 131072, Increment = 0.25M, FormatString = "0.##" };

			_xField.ValueChanged += (sender, e) => OnValueChanged();
			_yField.ValueChanged += (sender, e) => OnValueChanged();
			_zField.ValueChanged += (sender, e) => OnValueChanged();

			LayoutGrid.SetColumn(_xField, 0);
			LayoutGrid.SetColumn(_yField, 1);
			LayoutGrid.SetColumn(_zField, 2);

			grid.Children.Add(_xField);
			grid.Children.Add(_yField);
			grid.Children.Add(_zField);

			Children.Add(grid);
		}

		public override string PriorityHint => "H";

		public override bool SupportsType(VariableType type)
		{
			return type == VariableType.Vector;
		}

		protected override string GetName()
		{
			return OriginalName;
		}

		protected override string GetValue()
		{
			return $"{_xField.Text} {_yField.Text} {_zField.Text}";
		}

		protected override void OnSetProperty(MapDocument document)
		{
			var split = PropertyValue.Split(' ');
			var x = decimal.Parse(split[0]);
			var y = decimal.Parse(split[1]);
			var z = decimal.Parse(split[2]);
			_xField.Value = x;
			_yField.Value = y;
			_zField.Value = z;
		}
	}
}
