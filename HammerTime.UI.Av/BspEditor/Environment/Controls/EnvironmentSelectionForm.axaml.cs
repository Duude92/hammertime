using Avalonia;
using UI.Common;
using UI.BspEditor.Environment.Controls;
using UI.BspEditor;
using Sledge.BspEditor;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Layout;
using Avalonia.Media;
using Sledge.BspEditor.Environment;
using Sledge.BspEditor.Environment.Controls;
using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using AvGrid = Avalonia.Controls.Grid;

namespace UI.BspEditor;

public partial class EnvironmentSelectionForm : Window, IDisposable, IEnvironmentSelection
{
	private const double MaxButtonWidth = 300;
	private readonly IEnumerable<SerialisedEnvironment> _environments;

	public SerialisedEnvironment SelectedEnvironment { get; private set; }
    //Used for designer support
    public EnvironmentSelectionForm()
    {
        InitializeComponent();
    }

    public EnvironmentSelectionForm(IEnumerable<SerialisedEnvironment> environments)
	{
		_environments = environments;
		InitializeComponent();
		SelectedEnvironment = null;

		GameTable.Children.Clear();
		foreach (var g in _environments.GroupBy(x => x.Type).OrderBy(x => x.Key))
		{
			GameTable.Children.Add(new Label
			{
				Content = g.Key,
				FontWeight = FontWeight.Bold,
				Margin = new Thickness(0, 5, 0, 2)
			});

			foreach (var game in g)
			{
				var row = new AvGrid();
				row.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto) { SharedSizeGroup = "EnvironmentButton" });

				var btn = new Button
				{
					Content = new TextBlock
					{
						Text = game.Name,
						TextWrapping = TextWrapping.Wrap,
						TextTrimming = TextTrimming.CharacterEllipsis
					},
					HorizontalAlignment = HorizontalAlignment.Stretch,
					HorizontalContentAlignment = HorizontalAlignment.Left,
					MaxWidth = MaxButtonWidth,
					Margin = new Thickness(0, 2, 0, 2)
				};
				ToolTip.SetTip(btn, game.Name);
				var btnGame = game;
				btn.Click += (s, ev) => SelectGame(btnGame);
				row.Children.Add(btn);
				GameTable.Children.Add(row);
			}
		}

		if (!_environments.Any())
		{
			SelectedEnvironment = null;
			Close();
		}
	}

	private void SelectGame(SerialisedEnvironment environment)
	{
		SelectedEnvironment = environment;
		Close(DialogResult.OK);
	}

	public void Dispose()
	{
		return;
	}

    public Task<DialogResult> ShowDialogAsync()
    {
        var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner == null) throw new InvalidOperationException("The Avalonia application has no main window to own the compile dialog.");
        return ShowDialog<DialogResult>(owner);
    }
}
