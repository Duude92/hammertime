using Avalonia;
using Sledge.BspEditor.Editing;
using UI.Common;
using UI.BspEditor.Editing.Components.Visgroup;
using Sledge.BspEditor.Editing.Components.Visgroup;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Sledge.BspEditor.Documents;
using Sledge.Common;
using Sledge.Common.Translations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Vg = Sledge.BspEditor.Primitives.MapData.Visgroup;
using DrawingColor = System.Drawing.Color;
using UI.Common.UI;

namespace UI.BspEditor.Editing.Components.Visgroup
{
	public partial class VisgroupEditForm : Window, IManualTranslate, IVisgroupEditForm
	{
		private readonly List<Vg> _visgroups;
		private readonly List<Vg> _deleted;

		public VisgroupEditForm(MapDocument doc)
		{
			InitializeComponent();
			_visgroups = new List<Vg>(doc.Map.Data.Get<Vg>().Select(x => (Vg)x.Clone()));
			_deleted = new List<Vg>();
			UpdateVisgroups();
		}

		public void Translate(ITranslationStringProvider strings)
		{
			var prefix = GetType().FullName;
			Dispatcher.UIThread.Post(() =>
			{
				Title = strings.GetString(prefix, "Title");
				NameLabel.Text = strings.GetString(prefix, nameof(NameLabel));
				ColorLabel.Text = strings.GetString(prefix, nameof(ColorLabel));
				AddButton.Content = strings.GetString(prefix, nameof(AddButton));
				RemoveButton.Content = strings.GetString(prefix, nameof(RemoveButton));
				OkButton.Content = strings.GetString(prefix, nameof(OkButton));
				CancelButton.Content = strings.GetString(prefix, nameof(CancelButton));
			});
		}

		public async Task<DialogResult> ShowDialogAsync()
		{
			var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
			if (owner == null)
			{
				throw new InvalidOperationException("The Avalonia application has no main window to own the visgroup dialog.");
			}

			return await ShowDialog<DialogResult>(owner);
		}

		public void PopulateChangeLists(MapDocument doc, List<Vg> newVisgroups, List<Vg> changedVisgroups, List<Vg> deletedVisgroups)
		{
			foreach (var visgroup in _visgroups)
			{
				var original = doc.Map.Data.Get<Vg>().FirstOrDefault(x => x.ID == visgroup.ID);
				if (original == null) newVisgroups.Add(visgroup);
				else if (original.Name != visgroup.Name || original.Colour != visgroup.Colour) changedVisgroups.Add(visgroup);
			}

			deletedVisgroups.AddRange(_deleted.Where(x => doc.Map.Data.Get<Vg>().Any(y => y.ID == x.ID)));
		}

		private void UpdateVisgroups()
		{
			VisgroupPanel.Update(_visgroups.Select(visgroup => new VisgroupItem(visgroup.Name)
			{
				Colour = visgroup.Colour,
				Tag = visgroup
			}));
		}

		private void SelectionChanged(object sender, VisgroupItem visgroupItem)
		{
			var hasSelection = visgroupItem != null;
			ColourButton.IsEnabled = RemoveButton.IsEnabled = GroupName.IsEnabled = hasSelection;
			if (!hasSelection)
			{
				GroupName.Text = string.Empty;
				ColourButton.Background = Brushes.Transparent;
				return;
			}

			var visgroup = (Vg)visgroupItem.Tag;
			GroupName.Text = visgroup.Name;
			SetColourButtonColour(visgroup.Colour);
		}

		private void SetColourButtonColour(DrawingColor colour)
		{
			ColourButton.Background = colour.ToBrush();
			ColourButton.Foreground = colour.GetIdealForegroundColour().ToBrush();
		}

		private long GetNewID()
		{
			var ids = _visgroups.Select(x => x.ID).Union(_deleted.Select(x => x.ID)).ToList();
			return Math.Max(1, ids.Any() ? ids.Max() + 1 : 1);
		}

		private void AddGroup(object sender, RoutedEventArgs e)
		{
			var newGroup = new Vg
			{
				ID = GetNewID(),
				Colour = DrawingColor.AliceBlue,
				Name = "New Group",
				Visible = true
			};

			_visgroups.Add(newGroup);
			UpdateVisgroups();
			VisgroupPanel.SelectedVisgroup = new VisgroupItem(newGroup.Name) { Tag = newGroup };
			GroupName.SelectAll();
			GroupName.Focus();
		}

		private void RemoveGroup(object sender, RoutedEventArgs e)
		{
			var selected = VisgroupPanel.SelectedVisgroup;
			if (selected == null) return;

			var visgroup = (Vg)selected.Tag;
			_visgroups.Remove(visgroup);
			_deleted.Add(visgroup);
			UpdateVisgroups();
		}

		private void GroupNameChanged(object sender, TextChangedEventArgs e)
		{
			var selected = VisgroupPanel.SelectedVisgroup;
			if (selected == null) return;

			var visgroup = (Vg)selected.Tag;
			if (visgroup.Name == GroupName.Text) return;

			selected.Text = visgroup.Name = GroupName.Text;
			VisgroupPanel.UpdateVisgroupState(selected);
		}

		private async void ColourClicked(object sender, RoutedEventArgs e)
		{
			var selected = VisgroupPanel.SelectedVisgroup;
			if (selected == null) return;

			var visgroup = (Vg)selected.Tag;
			var colorView = new ColorView { Color = visgroup.Colour.ToAvaloniaColor() };
			var dialog = new Window
			{
				Title = ColorLabel.Text,
				Width = 390,
				Height = 440,
				CanResize = false,
				WindowStartupLocation = WindowStartupLocation.CenterOwner
			};
			var content = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
			content.Children.Add(colorView);
			var buttons = new StackPanel
			{
				Orientation = Orientation.Horizontal,
				HorizontalAlignment = HorizontalAlignment.Right,
				Spacing = 8
			};
			var ok = new Button { Content = OkButton.Content, MinWidth = 75 };
			var cancel = new Button { Content = CancelButton.Content, MinWidth = 75 };
			ok.Click += (_, _) => dialog.Close(true);
			cancel.Click += (_, _) => dialog.Close(false);
			buttons.Children.Add(ok);
			buttons.Children.Add(cancel);
			content.Children.Add(buttons);
			dialog.Content = content;

			if (await dialog.ShowDialog<bool>(this))
			{
				var color = colorView.Color;
				visgroup.Colour = DrawingColor.FromArgb(color.A, color.R, color.G, color.B);
				selected.Colour = visgroup.Colour;
				SetColourButtonColour(visgroup.Colour);
				VisgroupPanel.UpdateVisgroupState(selected);
			}
		}

		private void OkButtonClicked(object sender, RoutedEventArgs e)
		{
			Close(DialogResult.OK);
		}

		private void CancelButtonClicked(object sender, RoutedEventArgs e)
		{
			Close(DialogResult.Cancel);
		}
	}
}
