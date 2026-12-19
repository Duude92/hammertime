using Avalonia.Controls;
using UI.Shell;
using UI.BspEditor.Tools;
using Sledge.BspEditor.Tools;
using LogicAndTrick.Oy;
using Sledge.Common.Translations;
using System;
using Sledge.Shell;
using System.ComponentModel.Composition;
using Avalonia.Interactivity;
using Sledge.BspEditor.Tools.Vertex.Tools.Controls;
using UI.Common;

namespace UI.BspEditor.Tools;

[AutoTranslate]
[Export(typeof(IVertexScaleControl))]
public partial class VertexScaleControl : AvaloniaControl, IVertexScaleControl, IVertexSubControl
{
	#region Translations

	public string ScaleDistance { set => this.InvokeLater(() => ScaleDistanceLabel.Content = value); }
	public string Reset { set => this.InvokeLater(() => ResetDistanceButton.Content = value); }
	public string ResetOrigin { set => this.InvokeLater(() => ResetOriginButton.Content = value); }

	#endregion

	private bool _freeze;

	public VertexScaleControl()
	{
		_freeze = true;
		InitializeComponent();
		_freeze = false;

		//CreateHandle();
	}

	public void ResetValue()
	{
		_freeze = true;
		DistanceValue.Value = 100;
		Oy.Publish("VertexScaleTool:ValueReset", DistanceValue.Value);
		_freeze = false;
	}

	private void DistanceValueChanged(object sender, RoutedEventArgs e)
	{
		if (_freeze) return;
		Oy.Publish("VertexScaleTool:ValueChanged", DistanceValue.Value);
	}

	private void ResetDistanceClicked(object sender, RoutedEventArgs e)
	{
		ResetValue();
	}

	private void ResetOriginClicked(object sender, RoutedEventArgs e)
	{
		Oy.Publish("VertexScaleTool:ResetOrigin");
	}
}
