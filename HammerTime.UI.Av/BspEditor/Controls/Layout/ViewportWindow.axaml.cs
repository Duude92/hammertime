using Avalonia;
using Sledge.BspEditor.Controls;
using UI.BspEditor.Controls.Layout;
using UI.BspEditor.Components;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Sledge.BspEditor.Components;
using Sledge.BspEditor.Controls.Layout;

namespace UI.BspEditor.Controls.Layout;

public partial class ViewportWindow : Window
{
	public MapDocumentContainer MapDocumentContainer { get; }

	public ViewportWindow(MapDocumentControlWindowConfiguration config)
	{
		InitializeComponent();

		MapDocumentContainer = new MapDocumentContainer(config.WindowID)
		{
			//Dock = DockStyle.Fill
		};
		MainPanel.Children.Add(MapDocumentContainer);

		SetConfiguration(config);
	}

	public void SetConfiguration(MapDocumentControlWindowConfiguration config)
	{
		MapDocumentContainer.Table.Configuration = config.Configuration;
		MapDocumentContainer.Table.RowSizes = config.RowSizes;
		MapDocumentContainer.Table.ColumnSizes = config.ColumnSizes;

		WindowStartupLocation = WindowStartupLocation.Manual;
		Position = new PixelPoint(config.Size.Location.X, config.Size.Location.Y);
		Width = config.Size.Width >= 400 ? config.Size.Width : 800;
		Height = config.Size.Height >= 400 ? config.Size.Height : 600;
		WindowState = config.Maximised ? WindowState.Maximized : WindowState.Normal;
	}
}
