using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Sledge.BspEditor.Environment;
using Sledge.BspEditor.Environment.Controls;
using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Sledge.BspEditor;

public partial class EnvironmentSelectionForm : Window, IDisposable, IEnvironmentSelection
{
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
			//GameTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
			var esp = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Margin = new Thickness(5) };
			esp.Children.Add(new Label { Content = g.Key, FontWeight = Avalonia.Media.FontWeight.Bold /*Font = new Font(Font, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft */});
			esp.Children.Add(new Label { Content = "" });
			GameTable.Children.Add(esp);
			foreach (var game in g)
			{
				var gsp = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal };

				//GameTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
				gsp.Children.Add(new Label { Content = game.Name,/* Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft*/ });
				var btn = new Button { Content = @">>", Width = 40, Margin = new Thickness(5,2,5,2)};
				var btnGame = game;
				btn.Click += (s, ev) => SelectGame(btnGame);
				gsp.Children.Add(btn);
				GameTable.Children.Add(gsp);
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