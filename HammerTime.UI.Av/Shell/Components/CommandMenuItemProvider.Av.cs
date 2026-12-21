using Avalonia.Controls;
using UI.Shell.Registers;
using UI.Common.Shell.Menu;
using UI.Shell.Components;
using Sledge.Shell.Components;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Sledge.Common.Shell.Commands;
using Sledge.Common.Shell.Menu;
using Sledge.Shell.Registers;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Security.Policy;

namespace UI.Shell.Components
{
    [Export(typeof(IMenuItemProvider))]
    public class CommandMenuItemProvider : IMenuItemProvider
    {
        private readonly IEnumerable<Lazy<ICommand>> _commands;

        // Store the hotkey register so we know what the hotkey for each command is
        private readonly HotkeyRegister _hotkeys;

        [ImportingConstructor]
        internal CommandMenuItemProvider([ImportMany] IEnumerable<Lazy<ICommand>> commands, [Import] Lazy<HotkeyRegister> hotkeys)
        {
            _commands = commands;
            _hotkeys = hotkeys.Value;
        }

        public event EventHandler MenuItemsChanged;

        public IEnumerable<IMenuItem> GetMenuItems()
        {
            foreach (var export in _commands)
            {
                var ty = export.Value.GetType();
                var mia = ty.GetCustomAttributes(typeof(MenuItemAttribute), false).OfType<MenuItemAttribute>().FirstOrDefault();
                if (mia == null) continue;
                var icon = ty.GetCustomAttributes(typeof(MenuImageAttribute), false).OfType<MenuImageAttribute>().FirstOrDefault();

                var hotkey = _hotkeys.GetHotkey("Command:" + export.Value.GetID());
                var shortcut = _hotkeys.GetHotkeyString(hotkey);

                var allow = ty.GetCustomAttributes(typeof(AllowToolbarAttribute), false).OfType<AllowToolbarAttribute>().FirstOrDefault();

                var @namespace = icon?.ResourceType.Namespace.Substring(0, icon.ResourceType.Namespace.LastIndexOf('.'));

                Bitmap iconBitmap = null;
                if (icon != null)
                {
                    var uri = new Uri("avares://HammerTime.UI.Av/Resources/" + icon.ResourceName + ".png");
                    if (!AssetLoader.Exists(uri))
                        uri = new Uri("avares://HammerTime.UI.Av/Resources/" + icon.ResourceName.ToLower() + ".png");
                    if (AssetLoader.Exists(uri))
                        iconBitmap = new Bitmap(AssetLoader.Open(uri));
                }


                yield return new CommandMenuItem(export.Value, mia.Section, mia.Path, mia.Group, mia.OrderHint, iconBitmap, shortcut ?? "", allow?.Allowed != false);
            }
        }
    }
}
