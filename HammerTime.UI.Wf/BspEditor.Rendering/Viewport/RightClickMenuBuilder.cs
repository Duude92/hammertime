using System;
using Sledge.BspEditor.Rendering;
using UI.BspEditor.Rendering.Viewport;
using Sledge.BspEditor.Rendering.Viewport;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using LogicAndTrick.Oy;
using Sledge.Common.Shell.Commands;
using Sledge.Rendering.Cameras;

namespace UI.BspEditor.Rendering.Viewport
{
	public class RightClickMenuBuilder : IMenuBuilder
	{
		public ViewportEvent Event { get; }
		public IMapViewport Viewport { get; }
		public bool Intercepted { get; set; }
		private List<ToolStripItem> Items { get; }
		public bool IsEmpty => Items.Count == 0;

		public RightClickMenuBuilder(MapViewport viewport, ViewportEvent viewportEvent)
		{
			Event = viewportEvent;
			Viewport = viewport;
			Items = new List<ToolStripItem>
			{
				new CommandItem("BspEditor:Edit:Paste", new {AxisLock = (viewport.Viewport.Camera is OrthographicCamera camera)?
				camera.ViewType == OrthographicCamera.OrthographicType.Top?"Z":
				camera.ViewType == OrthographicCamera.OrthographicType.Front?"X":"Y":"3D" }),
				new CommandItem("BspEditor:Edit:PasteSpecial"),
				new ToolStripSeparator(),
				new CommandItem("BspEditor:Edit:Undo"),
				new CommandItem("BspEditor:Edit:Redo")
			};
}

public object CreateCommandItem(string commandId, object parameters = null)
{
	return new CommandItem(commandId, parameters);
}

public object AddCommand(string commandId, object parameters = null)
{
	var mi = CreateCommandItem(commandId, parameters) as ToolStripMenuItem;
	Items.Add(mi);
	return mi;
}

public object AddCallback(string description, Action callback)
{
	var mi = new ToolStripMenuItem(description);
	mi.Click += (s, e) => callback();
	Items.Add(mi);
	return mi;
}

public object AddSeparator()
{
	var mi = new ToolStripSeparator();
	Items.Add(mi);
	return mi;
}

public object AddGroup(string description)
{
	var g = new ToolStripMenuItem(description);
	Items.Add(g);
	return g;
}

public void Add(params object[] items)
{
	Items.AddRange(items.OfType<ToolStripItem>());
}

public void Clear()
{
	Items.Clear();
}

public void Populate(ContextMenuStrip menu)
{
	menu.Items.Clear();
	foreach (var command in Items)
	{
		menu.Items.Add(command);
	}
}

private class CommandItem : ToolStripMenuItem
{
	private readonly string _commandID;
	private readonly object _parameters;

	public CommandItem(string commandID, object parameters = null)
	{
		_commandID = commandID;
		_parameters = parameters;
		Click += RunCommand;

		var register = Sledge.Common.Container.Get<Sledge.Shell.Registers.CommandRegister>();
		var cmd = register.Get(_commandID);
		Text = cmd == null ? _commandID : cmd.Name;
	}

	private void RunCommand(object sender, EventArgs e)
	{
		Oy.Publish("Command:Run", new CommandMessage(_commandID, _parameters));
	}
}
	}
}
