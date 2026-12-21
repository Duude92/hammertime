using Avalonia;
using UI.BspEditor.Editing;
using Sledge.BspEditor.Editing;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using Sledge.BspEditor.Documents;
using System.Diagnostics;
using Interactivity = Avalonia.Interactivity;

namespace UI.BspEditor.Editing;

public partial class AboutDialog : Window
{
	public AboutDialog()
	{
		InitializeComponent();
		VersionLabel.Text = FileVersionInfo.GetVersionInfo(typeof(MapDocument).Assembly.Location).FileVersion;

	}
	public void OkButton_Click(object? sender, Interactivity.RoutedEventArgs e)
	{
		this.Close();
	}


}
