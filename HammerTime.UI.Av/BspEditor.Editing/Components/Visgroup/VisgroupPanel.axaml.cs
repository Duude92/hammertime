using Avalonia;
using UI.Common;
using UI.BspEditor.Editing.Components.Visgroup;
using UI.BspEditor.Editing;
using Sledge.BspEditor.Editing;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Sledge.BspEditor.Editing.Components.Visgroup;
using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using static UI.BspEditor.Editing.Components.Visgroup.VisgroupItem;
using UI.Common.UI;
namespace UI.BspEditor.Editing;

public partial class VisgroupPanel : UserControl
{
	public delegate void VisgroupToggledEventHandler(object sender, VisgroupItem visgroup, ECheckState state);
	public delegate void VisgroupSelectedEventHandler(object sender, VisgroupItem visgroup);

	/// <summary>
	/// Fires when the ECheckState of a visgroup has changed.
	/// </summary>
	public event VisgroupToggledEventHandler VisgroupToggled;

	/// <summary>
	/// Fires when a visgroup is selected.
	/// </summary>
	public event VisgroupSelectedEventHandler VisgroupSelected;

	private void OnVisgroupToggled(VisgroupItem visgroup, ECheckState state)
	{
		VisgroupToggled?.Invoke(this, visgroup, state);
	}

	private void OnVisgroupSelected(VisgroupItem visgroup)
	{
		VisgroupSelected?.Invoke(this, visgroup);
	}

	private bool _showCheckboxes = true;

	/// <summary>
	/// True to show the checkbox next to each visgroup
	/// </summary>
	public bool ShowCheckboxes
	{
		get => _showCheckboxes;
		set
		{
			_showCheckboxes = value;
			foreach (var node in GetAllNodes())
			{
				node.CheckBox.IsVisible = value;
			}
		}
	}

	/// <summary>
	/// Get the currently selected visgroup
	/// </summary>
	/// <returns></returns>
	public VisgroupItem SelectedVisgroup
	{
		get => (VisgroupTree.SelectedItem as TreeNode)?.Tag as VisgroupItem;
		set => VisgroupTree.SelectedItem = GetNodeForTag(value?.Tag);
	}

	public VisgroupPanel()
	{
		InitializeComponent();
	}

	private class TreeNode : TreeViewItem
	{
		protected override Type StyleKeyOverride => typeof(TreeViewItem);

		public CheckBox CheckBox { get; }
		public TextBlock Label { get; }
		public ECheckState CheckState { get; private set; }
		public bool IsDisabled { get; private set; }

		public string Text
		{
			get => Label.Text;
			set => Label.Text = value;
		}

		public TreeNode(string text, ECheckState checkState, bool disabled, bool showCheckbox, Action<TreeNode> onCheckboxClicked)
		{
			CheckBox = new CheckBox
			{
				IsThreeState = true,
				IsVisible = showCheckbox,
				MinWidth = 0,
				MinHeight = 0,
				Margin = new Thickness(0, 0, 4, 0),
				VerticalAlignment = VerticalAlignment.Center
			};
			CheckBox.Click += (_, _) => onCheckboxClicked(this);

			Label = new TextBlock
			{
				Text = text,
				VerticalAlignment = VerticalAlignment.Center
			};

			Header = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				VerticalAlignment = VerticalAlignment.Center,
				Children = { CheckBox, Label }
			};

			SetCheckState(checkState, disabled);
		}

		public void SetCheckState(ECheckState state, bool disabled)
		{
			CheckState = state;
			IsDisabled = disabled;
			CheckBox.IsEnabled = !disabled;
			CheckBox.IsChecked = state switch
			{
				ECheckState.Checked => true,
				ECheckState.Unchecked => false,
				_ => null
			};
		}

		internal void Expand()
		{
			IsExpanded = true;
		}
	}

	private void OnNodeCheckboxClicked(TreeNode node)
	{
		if (!ShowCheckboxes || node.IsDisabled) return;
		if (node.Tag is not VisgroupItem vis) return;

		// unchecked -> checked, checked -> unchecked, mixed -> unchecked
		var nextState = node.CheckState == ECheckState.Unchecked
			? ECheckState.Checked
			: ECheckState.Unchecked;
		node.SetCheckState(nextState, node.IsDisabled);
		OnVisgroupToggled(vis, nextState);
	}

	private void AddNode(TreeNode parent, List<VisgroupItem> visgroups, VisgroupItem visgroup)
	{
		var node = new TreeNode(visgroup.Text, visgroup.CheckState, visgroup.Disabled, ShowCheckboxes, OnNodeCheckboxClicked)
		{
			Tag = visgroup
		};
		ApplyNodeColors(node, visgroup);

		if (parent == null) VisgroupTree.Items.Add(node);
		else parent.Items.Add(node);

		var children = visgroups.Where(x => x.Parent == visgroup);
		foreach (var vg in children)
		{
			AddNode(node, visgroups, vg);
		}
	}

	/// <summary>
	/// Update the visgroup list with a list of visgroups and their current visible states.
	/// 
	/// The visible state of a visgroup may differ from the visible state of the objects
	/// in the visgroup. This method does not consider "mixed" visibility.
	/// </summary>
	public void Update(IEnumerable<VisgroupItem> visgroups)
	{
		var state = GetExpandState();
		var scrollViewer = VisgroupTree.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();
		var scrollOffset = scrollViewer?.Offset;

		Clear();
		var vgs = visgroups.ToList();
		foreach (var v in vgs.Where(x => x.Parent == null))
		{
			AddNode(null, vgs, v);
		}

		RestoreExpandState(state);

		if (scrollViewer != null && scrollOffset.HasValue)
		{
			var targetOffset = scrollOffset.Value;
			scrollViewer.Offset = targetOffset;
			Dispatcher.UIThread.Post(() => scrollViewer.Offset = targetOffset, DispatcherPriority.Loaded);
		}
	}

	private void RestoreExpandState(List<string> expanded)
	{
		foreach (var node in GetAllNodePaths().Where(x => expanded.Contains(x.Value)))
		{
			node.Key.Expand();
		}
	}

	private List<string> GetExpandState()
	{
		return GetAllNodePaths().Where(x => x.Key.IsExpanded).Select(x => x.Value).ToList();
	}

	private Dictionary<TreeNode, string> GetAllNodePaths()
	{
		return GetAllNodePaths(VisgroupTree.Items.OfType<TreeNode>().ToDictionary(x => x, x => x.Text));
	}

	private Dictionary<TreeNode, string> GetAllNodePaths(Dictionary<TreeNode, string> nodes)
	{
		var dic = new Dictionary<TreeNode, string>(nodes);

		var children = nodes.SelectMany(x => x.Key.Items.OfType<TreeNode>().Select(n => new { x, n }))
			.ToDictionary(x => x.n, x => x.x.Value + "/" + x.n.Text);
		if (children.Any())
		{
			foreach (var kv in GetAllNodePaths(children))
			{
				dic[kv.Key] = kv.Value;
			}
		}

		return dic;
	}

	private IEnumerable<TreeNode> GetAllNodes()
	{
		return GetAllNodes(VisgroupTree.Items.OfType<TreeNode>());
	}

	private IEnumerable<TreeNode> GetAllNodes(IEnumerable<TreeNode> nodes)
	{
		var n = nodes.ToList();
		return n.SelectMany(x => GetAllNodes(x.Items.OfType<TreeNode>())).Union(n);
	}

	/// <summary>
	/// Remove all nodes from the visgroup tree
	/// </summary>
	public void Clear()
	{
		VisgroupTree.Items.Clear();
	}

	/// <summary>
	/// Expand all nodes in the visgroup tree
	/// </summary>
	public void ExpandAllNodes()
	{
		foreach (var node in GetAllNodes())
		{
			node.Expand();
		}
	}

	/// <summary>
	/// Get the visgroup item in the tree with the given tag
	/// </summary>
	/// <param name="tag"></param>
	/// <returns></returns>
	public VisgroupItem GetItemForTab(object tag)
	{
		return GetNodeForTag(tag)?.Tag as VisgroupItem;
	}

	/// <summary>
	/// Get the treenode that matches a given visgroup id
	/// </summary>
	private TreeNode GetNodeForTag(object tag)
	{
		return GetAllNodes().FirstOrDefault(x => (x.Tag as VisgroupItem)?.Tag == tag);
	}

	/// <summary>
	/// Alter the properties of an item in the panel and redraw the interface.
	/// </summary>
	public void UpdateVisgroupState(VisgroupItem visgroup)
	{
		var node = GetNodeForTag(visgroup.Tag);
		if (node == null) return;

		node.Text = visgroup.Text;
		node.SetCheckState(visgroup.CheckState, visgroup.Disabled);
		ApplyNodeColors(node, visgroup);
		if (node.Tag is VisgroupItem i) i.Tag = visgroup.Tag;
	}

	private static void ApplyNodeColors(TreeNode node, VisgroupItem visgroup)
	{
		if (visgroup.Colour.A > 0)
		{
			node.Background = visgroup.Colour.ToBrush();
			node.Foreground = visgroup.Colour.GetIdealForegroundColour().ToBrush();
		}
		else
		{
			node.ClearValue(BackgroundProperty);
			node.ClearValue(ForegroundProperty);
		}
	}

	/// <summary>
	/// Get the ECheckState of a visgroup.
	/// </summary>
	public ECheckState GetCheckState(VisgroupItem visgroup)
	{
		var node = GetNodeForTag(visgroup.Tag);
		return GetCheckState(node);
	}

	/// <summary>
	/// Get the ECheckState of a tree node.
	/// </summary>
	private ECheckState GetCheckState(TreeNode node)
	{
		return node?.CheckState ?? ECheckState.Unchecked;
	}

	/// <summary>
	/// Get a dictionary of visgroup ids and their current check states.
	/// </summary>
	public Dictionary<VisgroupItem, ECheckState> GetAllCheckStates()
	{
		return GetAllNodes()
			.Where(x => x.Tag is VisgroupItem)
			.ToDictionary(x => (VisgroupItem)x.Tag, GetCheckState);
	}

	/// <summary>
	/// Get all the visgroup items in the tree as a flat list
	/// </summary>
	public List<VisgroupItem> GetAllItems()
	{
		return GetAllNodes().Select(x => x.Tag).OfType<VisgroupItem>().ToList();
	}

	/// <summary>
	/// Set the ECheckState of a visgroup.
	/// </summary>
	public void SetCheckState(VisgroupItem visgroup, ECheckState state)
	{
		var node = GetNodeForTag(visgroup.Tag);
		if (node == null) return;
		node.SetCheckState(state, node.IsDisabled);
	}

	private void NodeSelected(object sender, SelectionChangedEventArgs e)
	{
		OnVisgroupSelected(SelectedVisgroup);
	}
}
