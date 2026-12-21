using Avalonia;
using UI.BspEditor.Tools.Brush.Brushes.Controls;
using UI.BspEditor.Tools;
using Sledge.BspEditor.Tools;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Sledge.BspEditor.Tools.Brush;
using Sledge.BspEditor.Tools.Brush.Brushes.Controls;
using System;

namespace UI.BspEditor.Tools;

public partial class NumericControl : BrushControl, INumericControl
{
	private decimal _value;
	private int _precision = 2;

	public decimal Minimum
	{
		get => Numeric.Minimum;
		set => Numeric.Minimum = value;
	}

	public decimal Maximum
	{
		get => Numeric.Maximum;
		set => Numeric.Maximum = value;
	}

	public decimal Value
	{
		get => Numeric.Value.Value;
		set => Numeric.Value = _value = value;
	}

	public string LabelText
	{
		get => Label.Content as string;
		set => Label.Content = value;
	}

	public bool ControlEnabled
	{
		get => Numeric.IsEnabled;
		set => Numeric.IsEnabled = value;
	}

	public int Precision
	{
		get => _precision;
		set
		{
			_precision = Math.Max(0, value);
			if (Numeric != null) Numeric.FormatString = $"F{_precision}";
		}
	}

	public decimal Increment
	{
		get => Numeric.Increment;
		set => Numeric.Increment = value;
	}

	public NumericControl(IBrush brush) : base(brush)
	{
		InitializeComponent();
		Numeric.FormatString = $"F{_precision}";
		_value = Numeric.Value ?? 0;
	}

	public decimal GetValue()
	{
		return _value;
	}

	private void ValueChanged(object sender, RoutedEventArgs e)
	{
		_value = Numeric?.Value ?? 0;
		OnValuesChanged(Brush);
	}
}
