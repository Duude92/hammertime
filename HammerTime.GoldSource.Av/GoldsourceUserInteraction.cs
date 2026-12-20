using System.ComponentModel.Composition;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Controls.ApplicationLifetimes;
using Sledge.BspEditor.Environment.Goldsource;

namespace HammerTime.GoldSource.Av;

[Export(typeof(IGoldsourceUserInteraction))]
public sealed class GoldsourceUserInteraction : IGoldsourceUserInteraction
{
    public async Task<bool> ConfirmRunGame(string message)
    {
        var result = await ShowMessage(message, "Compile Successful!", true);
        return result;
    }

    public async Task ShowLaunchError(string message) => await ShowMessage(message, "Failed to launch!", false);

    private static async Task<bool> ShowMessage(string message, string title, bool confirm)
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime lifetime || lifetime.MainWindow == null) return false;
        var window = new Window
        {
            Title = title,
            Width = 420,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel
            {
                Margin = new Thickness(16),
                Spacing = 16,
                Children =
                {
                    new TextBlock { Text = message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new StackPanel
                    {
                        Orientation = Orientation.Horizontal,
                        HorizontalAlignment = HorizontalAlignment.Right,
                        Spacing = 8,
                        Children =
                        {
                            new Button { Content = confirm ? "Yes" : "OK", IsDefault = true, Name = "accept" },
                            new Button { Content = "No", IsCancel = true, Name = "cancel", IsVisible = confirm }
                        }
                    }
                }
            }
        };
        var buttons = ((StackPanel)window.Content).Children[1] as StackPanel;
        var accepted = false;
        buttons.Children[0].AddHandler(Button.ClickEvent, (_, _) => { accepted = true; window.Close(); });
        if (confirm) buttons.Children[1].AddHandler(Button.ClickEvent, (_, _) => window.Close());
        await window.ShowDialog(lifetime.MainWindow);
        return accepted;
    }
}
