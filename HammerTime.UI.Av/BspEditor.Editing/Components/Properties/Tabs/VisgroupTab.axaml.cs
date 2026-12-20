using System;
using Sledge.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing;
using UI.Shell;
using UI.Common;
using UI.BspEditor.Editing.Components.Visgroup;
using UI.BspEditor.Editing.Components.Properties.Tabs;
using Sledge.BspEditor.Editing.Components.Properties.Tabs;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Editing.Components.Visgroup;
using Sledge.BspEditor.Modification;
using Sledge.BspEditor.Modification.Operations.Data;
using Sledge.BspEditor.Primitives.MapObjectData;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.Common;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Context;
using Sledge.Common.Translations;
using Sledge.Shell;
using static UI.BspEditor.Editing.Components.Visgroup.VisgroupItem;

namespace UI.BspEditor.Editing.Components.Properties.Tabs
{
	/// <summary>
	/// Visgroups are a way to group multiple objects together in multiple different ways.
	/// Visgroups are hierarchical and an object can be a member of any number of visgroups.
	/// Membership of a visgroup implies membership of the visgroup's parent (and so on).
	/// 
	/// Visgroups are always available as long as at least one object is selected.
	/// Automatic visgroups are handled by the editor and are not available to be modified.
	/// </summary>
	[AutoTranslate]
	[Export(typeof(IAvaloniaObjectPropertyEditorTab))]
	public sealed partial class VisgroupTab : UserControl, IAvaloniaObjectPropertyEditorTab
	{
		private Dictionary<VisgroupItem, ECheckState> _state;
		private bool _objectColorChanged;
		private bool _settingColor;

		/// <inheritdoc />
		public string OrderHint => "Y";

		/// <inheritdoc />
		public Control Control => this;

		public string MemberOfGroup
		{
			get => lblMemberOfGroup.Text;
			set => this.InvokeLater(() => lblMemberOfGroup.Text = value);
		}

		public string EditVisgroups
		{
			get => btnEditVisgroups.Content as string;
			set => this.InvokeLater(() => btnEditVisgroups.Content = value);
		}

		/// <inheritdoc />
		public bool HasChanges => GetMembershipChanges().Count > 0 || _objectColorChanged;

		private event PropertyChangedEventHandler _propertyChanged;
		event PropertyChangedEventHandler INotifyPropertyChanged.PropertyChanged
		{
			add => _propertyChanged += value;
			remove => _propertyChanged -= value;
		}

		public VisgroupTab()
		{
			InitializeComponent();

			_state = new Dictionary<VisgroupItem, ECheckState>();
		}

		/// <inheritdoc />
		public bool IsInContext(IContext context, List<IMapObject> objects)
		{
			return context.TryGet("ActiveDocument", out MapDocument _)
				&& objects.Any(x => !(x is Root));
		}

		/// <inheritdoc />
		public Task SetObjects(MapDocument document, List<IMapObject> objects)
		{
			visgroupPanel.InvokeLater(() =>
			{
				_state = GetVisgroups(document, objects);
				PaintObjectColor(objects?.FirstOrDefault()?.Data.Get<ObjectColor>().FirstOrDefault()?.Color ?? Colour.GetRandomBrushColour());
				visgroupPanel.Update(_state.Keys);
			});
			return Task.CompletedTask;
		}

		/// <summary>
		/// Get the list of visgroup membership that has been changed since the objects were set.
		/// Indeterminate checkboxes are never a change.
		/// </summary>
		private Dictionary<Sledge.BspEditor.Primitives.MapData.Visgroup, bool> GetMembershipChanges()
		{
			var dic = new Dictionary<Sledge.BspEditor.Primitives.MapData.Visgroup, bool>();

			foreach (var checkState in visgroupPanel.GetAllCheckStates().Where(x => x.Value != ECheckState.Indeterminate))
			{
				if (_state.All(x => x.Key.Tag != checkState.Key.Tag)) continue;
				var state = _state.First(x => x.Key.Tag == checkState.Key.Tag);
				if (checkState.Value != state.Value) dic[(Sledge.BspEditor.Primitives.MapData.Visgroup)state.Key.Tag] = checkState.Value == ECheckState.Checked;
			}

			return dic;
		}

		/// <summary>
		/// Get the list of visgroups in the document and the membership states of the given objects.
		/// </summary>
		private Dictionary<VisgroupItem, ECheckState> GetVisgroups(MapDocument document, List<IMapObject> objects)
		{
			var d = new Dictionary<VisgroupItem, ECheckState>();
			if (document == null || objects == null) return d;

			var objGroups = objects
				.SelectMany(x => x.Data.Get<VisgroupID>().Select(v => new { Object = x, Visgroup = v.ID }))
				.GroupBy(x => x.Visgroup)
				.ToDictionary(x => x.Key, x => x.Count());

			foreach (var visgroup in document.Map.Data.Get<Sledge.BspEditor.Primitives.MapData.Visgroup>())
			{
				var id = visgroup.ID;
				var cs = ECheckState.Unchecked;
				if (objGroups.ContainsKey(id))
				{
					if (objGroups[id] == objects.Count) cs = ECheckState.Checked;
					else cs = ECheckState.Indeterminate;
				}
				d.Add(new VisgroupItem(visgroup.Name)
				{
					Tag = visgroup,
					CheckState = cs,
					Colour = visgroup.Colour
				}, cs);
			}

			return d;
		}

		/// <inheritdoc />
		public IEnumerable<IOperation> GetChanges(MapDocument document, List<IMapObject> objects)
		{
			var mc = GetMembershipChanges();
			if (mc.Count > 0)
				foreach (var mo in objects)
				{
					var visgroups = mo.Data.Get<VisgroupID>().ToDictionary(x => x.ID);
					foreach (var kv in mc)
					{
						var id = kv.Key.ID;
						if (kv.Value && !visgroups.ContainsKey(id))
						{
							// Object should be a member of this visgroup but it's not - add it
							yield return new AddMapObjectData(mo.ID, new VisgroupID(id));
						}
						else if (!kv.Value && visgroups.ContainsKey(id))
						{
							// Object should not be a member of this visgroup but it is - remove it
							yield return new RemoveMapObjectData(mo.ID, visgroups[id]);
						}
					}
				}

			if (_objectColorChanged)
			{
				var c = objectColorPicker.Color;
				var objColor = Color.FromArgb(c.A, c.R, c.G, c.B);
				foreach (var mo in objects)
				{
					var oldColor = mo.Data.Get<ObjectColor>();
					yield return new Transaction(
						new RemoveMapObjectData(mo.ID, oldColor),
						new AddMapObjectData(mo.ID, new ObjectColor(objColor))
					);
				}
			}
		}

		private void VisgroupToggled(object sender, VisgroupItem visgroup, ECheckState state)
		{
			_propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
		}

		private void EditVisgroupsClicked(object? sender, RoutedEventArgs e)
		{
			Oy.Publish("Command:Run", new CommandMessage("BspEditor:Map:Visgroups"));
		}

		private void PaintObjectColor(Color color)
		{
			_settingColor = true;
			_objectColorChanged = false;
			objectColorPicker.Color = Avalonia.Media.Color.FromArgb(color.A, color.R, color.G, color.B);
			_settingColor = false;
		}

		private void ObjectColorPicker_ColorChanged(object? sender, ColorChangedEventArgs e)
		{
			if (_settingColor) return;
			_objectColorChanged = true;
			_propertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasChanges)));
		}
	}
}
