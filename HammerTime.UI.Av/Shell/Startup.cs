using System;
using UI.Shell.Input;
using UI.Common;
using UI.Shell;
using Sledge.Shell;
using System.ComponentModel.Composition.Hosting;
using System.IO;
using System.Threading.Tasks;
using LogicAndTrick.Oy;
using Sledge.Common;
using Sledge.Shell.Input;
using static Avalonia.ClassicDesktopStyleApplicationLifetimeExtensions;
using Avalonia;

namespace UI.Shell
{
	/// <summary>
	/// Class to bootstrap the shell
	/// </summary>
	public static class Startup
	{
		/// <summary>
		/// Called before the composition container is created, but after the default catalog has been created.
		/// </summary>
		public static event EventHandler<AggregateCatalog> BuildCatalog;

		/// <summary>
		/// Optional hook to configure the Avalonia platform backend (e.g. UsePlatformDetect on non-Windows hosts).
		/// </summary>
		public static Func<AppBuilder, AppBuilder> ConfigurePlatform { get; set; }

		/// <summary>
		/// Run the shell as an application using a container from the application catalog
		/// </summary>
		public static void Run()
		{
			try
			{
				var catalog = new AggregateCatalog();

				catalog.Catalogs.Add(new ValidAssembliesInDirectoryContainer(AppDomain.CurrentDomain.BaseDirectory));
				BuildCatalog?.Invoke(null, catalog);

				var container = new CompositionContainer(catalog, CompositionOptions.DisableSilentRejection);

				Run(container);
			}
			catch (Exception e)
			{
				using (StreamWriter outputFile = new StreamWriter("./startup.log"))
				{
					outputFile.WriteLine(DateTime.Now);
					outputFile.WriteLine(".Net Version: {0}", Environment.Version.ToString());

					var path = Path.GetFullPath("./");
					outputFile.WriteLine($"Directory: {Path.GetFullPath("./")}");
					outputFile.WriteLine("Present files:");
                    foreach (var file in Directory.GetFiles(path))
                    {
						outputFile.WriteLine(new FileInfo(file).Length);
						outputFile.WriteLine(Path.GetFileName(file));
						outputFile.WriteLine("----");
                    }
                    outputFile.WriteLine(e.Message);
					outputFile.WriteLine(e.ToString());
				}
			}
		}

		/// <summary>
		/// Run the shell with a custom container
		/// </summary>
		/// <param name="container">The container</param>
		public static void Run(CompositionContainer container)
		{
			KeyboardState.Provider = new AvaloniaKeyboardState();
			Sledge.Common.Container.Initialise(container);

			//Application.EnableVisualStyles();
			//Application.SetCompatibleTextRenderingDefault(false);

			//Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
			//Application.ThreadException += (s, e) => UnhandledException(e.Exception);
			AppDomain.CurrentDomain.UnhandledException += (s, e) => UnhandledException(e.ExceptionObject as Exception);
			TaskScheduler.UnobservedTaskException += (s, e) =>
			{
				e.SetObserved();
				UnhandledException(e.Exception);
			};

			Oy.UnhandledException += (s, e) => UnhandledException(e.Exception);

			var appBuilder = AppBuilder.Configure(() => new SingleInstanceAv(container));
			if (ConfigurePlatform != null)
			{
				appBuilder = ConfigurePlatform(appBuilder);
			}
			else
			{
#if OS_WINDOWS
				appBuilder = appBuilder.UseWin32().UseSkia();
#else
				appBuilder = appBuilder.UseSkia();
#endif
			}

			appBuilder
				.LogToTrace()
				.StartWithClassicDesktopLifetime(new string[0]);

		}

		internal static void UnhandledException(Exception ex)
		{
			if (ex == null) return;
			try
			{
				Oy.Publish("Shell:UnhandledException", ex);
			}
			catch
			{
				// Exception in an exception? Oh dear...
			}
		}
	}
}
