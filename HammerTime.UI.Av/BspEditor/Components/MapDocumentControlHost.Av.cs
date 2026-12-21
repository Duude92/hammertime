using System;
using UI.Shell;
using UI.BspEditor.Controls.Layout;
using UI.BspEditor.Controls;
using UI.BspEditor.Components;
using Sledge.BspEditor.Components;
using Sledge.Rendering.Engine;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using LogicAndTrick.Oy;
using Sledge.BspEditor.Controls;
using Sledge.BspEditor.Controls.Layout;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Primitives.MapData;
using Sledge.BspEditor.Primitives.MapObjectData;
using Sledge.Common.Shell.Documents;
using Sledge.Common.Shell.Hooks;
using Sledge.Common.Shell.Settings;
using Sledge.Shell;

namespace UI.BspEditor.Components
{
	/// <summary>
	/// The map document controls are shared between all map documents.
	/// This class is the main control host. It manages the table split panel
	/// as well as the child controls inside. Table and control configurations
	/// are saved.
	/// </summary>
	[Export(typeof(IUIShutdownHook))]
	[Export(typeof(IUIStartupHook))]
	[Export(typeof(ISettingsContainer))]
	[Export(typeof(IMapDocumentControlHost))]
	[Export]
	public class MapDocumentControlHost : Panel, ISettingsContainer, IUIShutdownHook, IUIStartupHook, IMapDocumentControlHost
    {
		private readonly IEnumerable<Lazy<IMapDocumentControlFactory>> _controlFactories;
		private readonly Window _shell;
		private ContextMenu _contextMenu;

		public static MapDocumentControlHost Instance { get; private set; }

		private MapDocumentContainer MainWindow { get; set; }
		private List<ViewportWindow> Windows { get; set; }
		private MapDocument _activeDocument { get; set; }

		// Be careful to ensure this is created on the UI thread

		[ImportingConstructor]
		public MapDocumentControlHost(
			[ImportMany] IEnumerable<Lazy<IMapDocumentControlFactory>> controlFactories,
			[Import("Shell")] Window shell
		)
		{
			_controlFactories = controlFactories;
			_shell = shell;
            IMapDocumentControlHost.Instance = this;

        }

        public void OnUIStartup()
		{
			Instance = this;
			MainWindow = new MapDocumentContainer(0)
			{
				//Dock = DockStyle.Fill
			};

			Children.Add(MainWindow);
			Windows = new List<ViewportWindow>();
			_shell.AddHandler(PointerPressedEvent, OnWindowPointerPressed, RoutingStrategies.Tunnel);

			Oy.Subscribe<IDocument>("Document:Activated", document =>
			{
				if (document is MapDocument mapDocument) _activeDocument = mapDocument;
			});

			TrySetControlHost();
			_shell.Opened += (_, __) => TrySetControlHost();
		}

		private void TrySetControlHost()
		{
			var handle = _shell.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
			if (handle == IntPtr.Zero) return;
			var w = (uint)Math.Max(1, MainWindow?.Bounds.Width > 0 ? MainWindow.Bounds.Width : _shell.Bounds.Width);
			var h = (uint)Math.Max(1, MainWindow?.Bounds.Height > 0 ? MainWindow.Bounds.Height : _shell.Bounds.Height);
			Engine.Interface.SetControlHost(handle, w, h);
		}

		public void OnUIShutdown()
		{
			foreach (var container in GetContainers())
			{
				container.MapDocumentControls.ForEach(x => x.Dispose());
				container.MapDocumentControls.Clear();
			}
		}

		// Configs

		public IEnumerable<IMapDocumentControlWindowConfiguration> GetConfigurations()
		{
			yield return new MapDocumentControlWindowConfiguration(null, MainWindow);
			foreach (var window in Windows)
			{
				yield return new MapDocumentControlWindowConfiguration(window, window.MapDocumentContainer);
			}
		}

		public void SetConfigurations(IEnumerable<IMapDocumentControlWindowConfiguration> configurations)
		{
			_shell.InvokeSync(() =>
			{
				foreach (var conf in configurations)
				{
					var config = conf as MapDocumentControlWindowConfiguration;
                    if (config.WindowID == 0)
					{
						RemoveInvalidCells(MainWindow, config.Configuration);

						MainWindow.Table.Configuration = config.Configuration;
						MainWindow.Table.RowSizes = config.RowSizes;
						MainWindow.Table.ColumnSizes = config.ColumnSizes;

						PopulateEmptyCells(MainWindow);
					}
					else
					{
						var window = GetWindow(config.WindowID);
						if (window == null) continue;

						RemoveInvalidCells(window.MapDocumentContainer, config.Configuration);

						window.SetConfiguration(config);

						PopulateEmptyCells(window.MapDocumentContainer);
					}
				}
			});
		}

		private void RemoveInvalidCells(MapDocumentContainer container, TableSplitConfiguration config)
		{
			var recs = config.Rectangles.ToList();
			foreach (var control in container.Table.Children.OfType<Avalonia.Controls.Control>().ToList())
			{
				var pos = container.Table.GetPositionFromControl(control);
				var mdc = container.MapDocumentControls.FirstOrDefault(x => x.Control.Control == control);
				if (recs.Any(x => x.X == pos.Column && x.Y == pos.Row)) continue;

				container.Table.Children.Remove(control);
				if (mdc == null) continue;

				container.MapDocumentControls.Remove(mdc);
				mdc.Dispose();
			}
		}

		private void PopulateEmptyCells(MapDocumentContainer container)
		{
			var loop = HostedControl.Default(container.WindowID);
			var index = 0;
			foreach (var rec in container.Table.Configuration.Rectangles)
			{
				var i = rec.Y;
				var j = rec.X;

				var c = container.MapDocumentControls.FirstOrDefault(x => x.Row == i && x.Column == j);
				if (c != null) continue;

				var hc = new HostedControl
				{
					WindowID = container.WindowID,
					Row = i,
					Column = j,
					Type = loop[index].Type,
					Serialised = loop[index].Serialised
				};
				index = (index + 1) % loop.Count;

				var ctrl = MakeControl(hc.Type, hc.Serialised);
				if (ctrl != null) container.SetControl(ctrl, hc.Column, hc.Row);
			}
		}

		// Windows

		private ViewportWindow GetWindow(int windowId)
		{
			return Windows.FirstOrDefault(x => x.MapDocumentContainer.WindowID == windowId);
		}

		private ViewportWindow CreateWindow(MapDocumentControlWindowConfiguration config)
		{
			var window = new ViewportWindow(config);
			window.AddHandler(PointerPressedEvent, OnWindowPointerPressed, RoutingStrategies.Tunnel);
			window.Closed += DestroyWindow;
			Windows.Add(window);
			window.Show(_shell);
			return window;
		}

		private void DestroyWindow(object sender, EventArgs e)
		{
			var window = (ViewportWindow)sender;
			Windows.Remove(window);
			window.RemoveHandler(PointerPressedEvent, OnWindowPointerPressed);
			window.Closed -= DestroyWindow;
			window.MapDocumentContainer.Dispose();
			if (window.IsVisible) window.Close();
		}

		public void CreateNewWindow()
		{
			_shell.InvokeSync(() =>
			{
				var nextId = Enumerable.Range(1, Windows.Count + 1).Except(Windows.Select(x => x.MapDocumentContainer.WindowID)).First();
				var window = CreateWindow(MapDocumentControlWindowConfiguration.Default(nextId));
				var container = window.MapDocumentContainer;
				foreach (var hc in HostedControl.Default(nextId))
				{
					if (UpdateControl(hc)) continue;
					var ctrl = MakeControl(hc.Type, hc.Serialised);
					if (ctrl != null) container.SetControl(ctrl, hc.Column, hc.Row);
				}
			});
		}

		// Containers

		private IEnumerable<MapDocumentContainer> GetContainers()
		{
			yield return MainWindow;
			foreach (var w in Windows) yield return w.MapDocumentContainer;
		}

		private MapDocumentContainer GetContainer(int windowId)
		{
			return GetContainers().FirstOrDefault(x => x.WindowID == windowId);
		}

		// Settings

		string ISettingsContainer.Name => "Sledge.BspEditor.Components.MapDocumentControlHost";
		public bool ValuesLoaded { get; private set; } = false;

		public IEnumerable<SettingKey> GetKeys()
		{
			yield break;
		}

		public void LoadValues(ISettingsStore store)
		{
			var windowConfigs = store.Get<List<MapDocumentControlWindowConfiguration>>("WindowConfigurations")
								?? new List<MapDocumentControlWindowConfiguration> { new MapDocumentControlWindowConfiguration() };

			var containers = GetContainers().ToList();
			var windowIds = windowConfigs.Select(x => x.WindowID).Union(containers.Select(x => x.WindowID)).ToList();

			// Ensure that controls are created on the UI thread
			_shell.InvokeSync(() =>
			{
				foreach (var id in windowIds)
				{
					var config = windowConfigs.FirstOrDefault(x => x.WindowID == id);
					var container = containers.FirstOrDefault(x => x.WindowID == id);
					if (config == null)
					{
						if (!(container?.WindowID > 0)) continue;

						var window = GetWindow(container.WindowID);
						if (window != null) DestroyWindow(window, EventArgs.Empty);
					}
					else if (container == null)
					{
						CreateWindow(config);
					}
					else if (config.WindowID > 0)
					{
						var window = GetWindow(container.WindowID);
						window?.SetConfiguration(config);
					}
					else
					{
						if (config.Configuration.IsValid()) container.Table.Configuration = config.Configuration;
						container.Table.RowSizes = config.RowSizes;
						container.Table.ColumnSizes = config.ColumnSizes;
					}
				}

				var controls = store.Get<List<HostedControl>>("Controls");
				if (controls == null || !controls.Any())
				{
					controls = HostedControl.Default(0);
				}

				foreach (var hc in controls)
				{
					if (UpdateControl(hc)) continue;
					var ctrl = MakeControl(hc.Type, hc.Serialised);
					var container = GetContainer(hc.WindowID);
					if (container != null && ctrl != null) container.SetControl(ctrl, hc.Column, hc.Row);
				}
				ValuesLoaded = true;
			});
		}

		public void StoreValues(ISettingsStore store)
		{
			var config = GetContainers().Select(x => new MapDocumentControlWindowConfiguration(GetWindow(x.WindowID), x)).ToList();
			store.Set("WindowConfigurations", config);

			var controls = new List<HostedControl>();

			foreach (var con in GetContainers())
			{
				foreach (var mdc in con.MapDocumentControls)
				{
					controls.Add(new HostedControl
					{
						WindowID = con.WindowID,
						Row = mdc.Row,
						Column = mdc.Column,
						Type = mdc.Control.Type,
						Serialised = mdc.Control.GetSerialisedSettings()
					});
				}
			}

			store.Set("Controls", controls);
		}

		// Create and update controls

		public IEnumerable<IMapDocumentControl> GetControls()
		{
			return GetContainers().SelectMany(x => x.MapDocumentControls).Select(x => x.Control);
		}

		private bool UpdateControl(HostedControl hc)
		{
			var container = GetContainer(hc.WindowID);
			if (container == null) return false;

			// Try and find the control in the same slot
			var controlAt = container.Table.GetControlFromPosition(hc.Column, hc.Row);
			if (controlAt == null) return false;

			// Find the corresponding map document control
			var mdc = container.MapDocumentControls.FirstOrDefault(x => x.Control.Control == controlAt);
			if (mdc == null) return false;

			// Ensure that the control is the type we want
			var factory = _controlFactories.FirstOrDefault(x => x.Value.Type == hc.Type)?.Value;
			if (factory == null || !factory.IsType(mdc.Control)) return false;

			// Update the control instead of replacing it
			mdc.Control.SetSerialisedSettings(hc.Serialised);
			return true;
		}

		private IMapDocumentControl MakeControl(string type, string serialised)
		{
			var ctrl = _controlFactories.FirstOrDefault(x => x.Value.Type == type)?.Value.Create();
			ctrl?.SetSerialisedSettings(serialised);
			return ctrl;
		}

		// Context menu

		private HostedControl _contextControl;

		private void CreateContextMenu()
		{
			if (_contextMenu != null) return;

			_contextMenu = new ContextMenu();
			foreach (var cf in _controlFactories.Select(x => x.Value))
			{
				if (_contextMenu.Items.Count > 0) _contextMenu.Items.Add(new Separator());
				foreach (var kv in cf.GetStyles())
				{
					var item = new ContextMenuItem(kv.Value, cf.Type, kv.Key);
					item.Click += SetContextControl;
					_contextMenu.Items.Add(item);
				}
			}

			_contextMenu.Closed += (s, e) => _contextControl = null;
		}

		private void SetContextControl(object sender, RoutedEventArgs e)
		{
			if (_contextControl == null || !(sender is ContextMenuItem mi)) return;

			var container = GetContainer(_contextControl.WindowID);
			if (container == null) return;

			var hc = new HostedControl
			{
				WindowID = _contextControl.WindowID,
				Row = _contextControl.Row,
				Column = _contextControl.Column,
				Type = mi.Type,
				Serialised = mi.Style
			};

			var tags = mi.Style.Split('/');
			if (tags[0] == "PerspectiveCamera" && tags.Length > 1 && _activeDocument != null)
			{
				var tl = _activeDocument.Map.Data.GetOne<DisplayFlags>() ?? new DisplayFlags();
				var dd = _activeDocument.Map.Data.GetOne<DisplayData>() ?? new DisplayData();

				switch (tags[1])
				{
					case "Skybox":
						var data = _activeDocument.Map.Root.Data.Get<EntityData>().FirstOrDefault();
						var skyname = data?.Get<string>("skyname", null);

						var environment = _activeDocument.Environment;
						var sky = environment.GetSkyboxes().FirstOrDefault(x => x.Name == skyname);
						if (sky == null) return;

						tl.ToggleSkybox = !tl.ToggleSkybox;
						dd.SkyboxName = skyname;
						break;

					case "Wireframe":
						tl.Wireframe = !tl.Wireframe;
						break;

					case "View":
						break;

					default:
						return;
				}

				_activeDocument.Map.Data.Replace(dd);
				_activeDocument.Map.Data.Replace(tl);
				Oy.Publish("SettingsChanged", new object());
			}

			_shell.InvokeSync(() =>
			{
				if (UpdateControl(hc)) return;
				var ctrl = MakeControl(hc.Type, hc.Serialised);
				if (ctrl != null) container.SetControl(ctrl, hc.Column, hc.Row);
			});
		}

		private void OnWindowPointerPressed(object sender, PointerPressedEventArgs e)
		{
			if (!e.GetCurrentPoint(null).Properties.IsRightButtonPressed) return;

			MapDocumentContainer container = null;
			if (sender == _shell) container = MainWindow;
			else if (sender is ViewportWindow vw) container = vw.MapDocumentContainer;
			if (container == null || !container.IsVisible) return;

			foreach (var control in container.Table.Children.OfType<Control>())
			{
				var mapped = e.GetPosition(control);
				if (mapped.X >= 0 && mapped.X < 60 && mapped.Y >= 0 && mapped.Y < 22
					&& mapped.X <= control.Bounds.Width && mapped.Y <= control.Bounds.Height)
				{
					var pos = container.Table.GetPositionFromControl(control);
					var hc = new HostedControl
					{
						WindowID = container.WindowID,
						Row = pos.Row,
						Column = pos.Column,
					};
					var mdc = GetControls().FirstOrDefault(x => x.Control == control);
					ShowContextMenu(hc, mdc, control);
					e.Handled = true;
					return;
				}
			}
		}

		private void ShowContextMenu(HostedControl control, IMapDocumentControl mdc, Control targetControl)
		{
			CreateContextMenu();
			var tl = _activeDocument?.Map.Data.GetOne<DisplayFlags>() ?? new DisplayFlags();

			foreach (var cmi in _contextMenu.Items.OfType<ContextMenuItem>())
			{
				var f = _controlFactories.Select(x => x.Value).FirstOrDefault(x => x.Type == cmi.Type);
				cmi.IsChecked = f != null && mdc != null && f.IsStyle(mdc, cmi.Style, tl);
			}

			_contextControl = control;
			_contextMenu.Open(targetControl);
		}

		private class ContextMenuItem : MenuItem
		{
			protected override Type StyleKeyOverride => typeof(MenuItem);

			public string Type { get; }
			public string Style { get; }

			public ContextMenuItem(string text, string type, string style) : base()
			{
				Header = text;
				ToggleType = MenuItemToggleType.CheckBox;
				Type = type;
				Style = style;
			}
		}

		private class HostedControl
		{
			public int WindowID { get; set; }
			public int Row { get; set; }
			public int Column { get; set; }
			public string Type { get; set; }
			public string Serialised { get; set; }

			public static List<HostedControl> Default(int windowId)
			{
				return new List<HostedControl>
				{
					new HostedControl { WindowID = windowId, Row = 0, Column = 0, Type = "MapViewport", Serialised = "PerspectiveCamera/", },
					new HostedControl { WindowID = windowId, Row = 0, Column = 1, Type = "MapViewport", Serialised = "OrthographicCamera/Top" },
					new HostedControl { WindowID = windowId, Row = 1, Column = 0, Type = "MapViewport", Serialised = "OrthographicCamera/Front" },
					new HostedControl { WindowID = windowId, Row = 1, Column = 1, Type = "MapViewport", Serialised = "OrthographicCamera/Side" },
				};
			}
		}
	}
}
