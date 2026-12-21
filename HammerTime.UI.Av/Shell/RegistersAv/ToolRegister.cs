using System;
using UI.Shell.Registers;
using Sledge.Shell.Registers;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LogicAndTrick.Oy;
using Sledge.Common.Logging;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Context;
using Sledge.Common.Shell.Documents;
using Sledge.Common.Shell.Hooks;
using Sledge.Common.Shell.Hotkeys;

namespace UI.Shell.Registers
{
    /// <summary>
    /// The tool register controls tools
    /// </summary>
    [Export(typeof(IStartupHook))]
    [Export(typeof(IHotkeyProvider))]
    public class ToolRegister : IStartupHook, IHotkeyProvider
    {
        // The tool register needs direct access to the shell
        [Import] private Forms.Shell _shell;
        [ImportMany] private IEnumerable<Lazy<ITool>> _tools;

        public async Task OnStartup()
        {
            // Register the exported tools
            foreach (var export in _tools.OrderBy(x => OrderHintAttribute.GetOrderHint(x.Value.GetType())))
            {
                Log.Debug(nameof(ToolRegister), "Loaded: " + export.Value.GetType().FullName);
                _components.Add(export.Value);
            }

            // Subscribe to context changes
            Oy.Subscribe<IContext>("Context:Changed", ContextChanged);

            Oy.Subscribe<string>("ActivateTool", async x =>
            {
                await ActivateTool(_components.FirstOrDefault(t => t.Name == x));
            });
            Oy.Subscribe<ITool>("ActivateTool", ActivateTool);
        }

        private readonly List<ITool> _components;
        private readonly Dictionary<System.Drawing.Image, Bitmap> _iconBitmaps = new();

        public ToolRegister()
        {
            _components = new List<ITool>();
        }

        public IEnumerable<IHotkey> GetHotkeys()
        {
            return _tools.Select(x => x.Value).Select(x => new SwitchToolHotkey(x));
        }

        private async Task ContextChanged(IContext context)
        {
            var activeDocument = context.Get<IDocument>("ActiveDocument");
            var activeTool = context.Get<ITool>("ActiveTool");
            var toolsInContext = _components.Where(x => (activeDocument?.Capabilities.Contains(x.ToolCapability) ?? false) && x.IsInContext(context)).ToList();

            // If there are any tools available, or the active tool exists
            // And if the active tool isn't in context
            // Then activate the first available tool
            if ((toolsInContext.Any() || activeTool != null) && !toolsInContext.Contains(activeTool))
            {
                // This will change the context anyway so return immediately
                activeTool = toolsInContext.FirstOrDefault();
                await ActivateTool(activeTool);
                return;
            }

            _shell.Invoke(delegate
            {
                //_shell.ToolsContainer.SuspendLayout();
                _shell.ToolsContainer.Children.Clear();
                foreach (var tl in toolsInContext)
                {


                    var toolButton = new Button()
                    {
                        Content = CreateIconContent(tl.Icon),
                        Name = tl.Name,
                        //IsChecked = tl == activeTool,

                        Padding = new Thickness(0),
                        Width = 36,
                        Height = 36,
                    };
                    //TODO: Implement separate Button with checked class and tooltip
                    if (tl == activeTool)
                        toolButton.Classes.Add("checked");
                    else
                        toolButton.Classes.Remove("checked");
                    toolButton.Click += async (s, ea) => await ActivateTool(tl);
                    ToolTip.SetTip(toolButton, tl.Name);
                    toolButton.PointerEntered += (_, _) => Oy.Publish("Status:Information", tl.Name);
                    toolButton.PointerExited += (_, _) => Oy.Publish("Status:Information", "");
                    //var toolButton = new ToolStripButton("", tl.Icon, async (s, ea) => await ActivateTool(tl), tl.Name)
                    //{
                    //    Checked = tl == activeTool,
                    //    ToolTipText = tl.Name,
                    //    DisplayStyle = ToolStripItemDisplayStyle.Image,
                    //    ImageScaling = ToolStripItemImageScaling.None,
                    //    AutoSize = false,
                    //    Width = 36,
                    //    Height = 36
                    //};
                    _shell.ToolsContainer.Children.Add(toolButton);
                }
                //_shell.ToolsContainer.ResumeLayout();
            });
        }

        private Control CreateIconContent(object icon)
        {
            if (icon is Control control) return control;
            if (icon is IImage avaloniaImage) return new Image { Source = avaloniaImage };
            if (icon is not System.Drawing.Image drawingImage) return null;

            if (!_iconBitmaps.TryGetValue(drawingImage, out var bitmap))
            {
                using var stream = new MemoryStream();
                drawingImage.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                stream.Position = 0;
                bitmap = new Bitmap(stream);
                _iconBitmaps.Add(drawingImage, bitmap);
            }

            return new Image { Source = bitmap };
        }

        private async Task ActivateTool(ITool tool)
        {
            await Task.WhenAll(
                Oy.Publish("Tool:Activated", tool),
                Oy.Publish(tool == null ? "Context:Remove" : "Context:Add", new ContextInfo("ActiveTool", tool))
            );
        }

        public class SwitchToolHotkey : IHotkey
        {
            public ITool Tool { get; set; }
            public string ID => Tool.Name;
            public string Name => Tool.Name;
            public string Description => Tool.Name;
            public string DefaultHotkey { get; }

            public SwitchToolHotkey(ITool tool)
            {
                Tool = tool;
                var dha = tool.GetType().GetCustomAttributes(typeof(DefaultHotkeyAttribute), false).OfType<DefaultHotkeyAttribute>().FirstOrDefault();
                DefaultHotkey = dha?.Hotkey;
            }

            public Task Invoke()
            {
                return Oy.Publish("ActivateTool", Tool);
            }

            public bool IsInContext(IContext context)
            {
                return Tool.IsInContext(context);
            }
        }
    }
}
