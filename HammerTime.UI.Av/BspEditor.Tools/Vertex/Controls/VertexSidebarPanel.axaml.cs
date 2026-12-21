using Avalonia;
using Sledge.BspEditor.Tools;
using UI.Shell;
using UI.BspEditor.Tools.Vertex.Controls;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Tools.Vertex;
using Sledge.BspEditor.Tools.Vertex.Tools;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Context;
using Sledge.Common.Translations;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using Sledge.Shell;
using System.Linq;

namespace UI.BspEditor.Tools.Vertex.Controls;

[Export(typeof(ISidebarComponent))]
[OrderHint("F")]
[AutoTranslate]
public partial class VertexSidebarPanel : UserControl, ISidebarComponent, IManualTranslate
{
	[Import] private VertexTool _tool;
	[ImportMany] private IEnumerable<Lazy<VertexSubtool>> _subTools;

	public string Title { get; set; } = "Vertex Tool";
	public object Control => this;

	public VertexSidebarPanel()
	{
		InitializeComponent();

		Oy.Subscribe<VertexTool>("Tool:Activated", t =>
		{
			SetSelectedTool(t.CurrentSubTool?.GetType());
		});
		Oy.Subscribe<Type>("VertexTool:SubToolChanged", t =>
		{
			SetSelectedTool(t);
		});
	}

	public void Translate(ITranslationStringProvider strings)
	{
		//CreateHandle();
		var prefix = GetType().FullName;
		this.InvokeLater(() =>
		{
			Title = strings.GetString(prefix, "Title") ?? Title;
			DeselectAllButton.Content = strings.GetString(prefix, "DeselectAll") ?? DeselectAllButton.Content;
			ResetButton.Content = strings.GetString(prefix, "ResetToOriginal") ?? ResetButton.Content;
		});
	}

	public bool IsInContext(IContext context)
	{
		return context.TryGet("ActiveTool", out VertexTool _);
	}

	public void SelectTool(Type tool)
	{
		Oy.Publish("VertexTool:SetSubTool", tool);
	}

	public void SetSelectedTool(Type tool)
	{
		AddToolButtons();

		foreach (RadioButton rb in ButtonLayoutPanel.Children)
		{
			if (rb.Tag as Type != tool) rb.IsChecked = false;
			else if (rb.IsChecked != true) rb.IsChecked = true;
		}

		var t = _tool.CurrentSubTool;
		if (t == null)
		{
			ControlPanel.Header = "";
			ControlPanel.Content = null;
			return;
		}

		ControlPanel.Header = t.Title;
		ControlPanel.Content = t.GetControl<Control>();
	}

	public void AddToolButtons()
	{
		if (ButtonLayoutPanel.Children.Count > 0) return;

		foreach (var subTool in _subTools.Select(x => x.Value).OrderBy(x => x.OrderHint))
		{
			AddSubTool(subTool);
		}
	}

	private void AddSubTool(VertexSubtool tool)
	{
		var rdo = new RadioButton
		{
			Name = tool.Title,
			Content = tool.Title,
			//AutoSize = true,
			Margin = new Thickness(1),
			Tag = tool.GetType()
		};
		rdo.Click += (sender, e) => SelectTool((sender as RadioButton)?.Tag as Type);
		if (ButtonLayoutPanel.Children.Count == 0) rdo.IsChecked = true;
		ButtonLayoutPanel.Children.Add(rdo);
		//ButtonLayoutPanel.Size = ButtonLayoutPanel.GetPreferredSize(rdo.Size);
	}

	private void DeselectAllButtonClicked(object sender, RoutedEventArgs e)
	{
		Oy.Publish("VertexTool:DeselectAll", String.Empty);
	}

	private void ResetButtonClicked(object sender, RoutedEventArgs e)
	{
		Oy.Publish("VertexTool:Reset", String.Empty);
	}
}
