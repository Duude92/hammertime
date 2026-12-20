using Avalonia;
using UI.Shell;
using Sledge.Shell;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Data.Core.Plugins;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;
using Avalonia.Threading;
using UI.Shell.Forms;
using System;
using System.ComponentModel.Composition.Hosting;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace UI.Shell;

public partial class SingleInstanceAv : Application
{
    private CompositionContainer _container;

    internal Forms.Shell Shell { get; set; }
    public SingleInstanceAv() : this(null)
    {
        AvaloniaXamlLoader.Load(this);
    }
    public SingleInstanceAv(CompositionContainer container)
    {
        _container = container;
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        Dispatcher.UIThread.UnhandledException += (s, e) =>
        {
            e.Handled = true;
            Startup.UnhandledException(e.Exception);
        };

        // Line below is needed to remove Avalonia data validation.
        // Without this line you will get duplicate validations from both Avalonia and CT
        BindingPlugins.DataValidators.RemoveAt(0);
        if (_container is null)
        {
            base.OnFrameworkInitializationCompleted();

            return;
        }


        Shell = _container.GetExport<Forms.Shell>().Value;


        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            using var iconStream = AssetLoader.Open(new Uri("avares://HammerTime.UI.Av/Resources/Sledge.ico"));
            Shell.Icon = new WindowIcon(iconStream);
            desktop.MainWindow = Shell;
        }
        else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform)
        {
            singleViewPlatform.MainView = Shell;
        }

        base.OnFrameworkInitializationCompleted();
    }
}
