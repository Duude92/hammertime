using LogicAndTrick.Oy;
using UI.Shell.Settings;
using Sledge.Shell.Settings;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Hooks;
using Sledge.Common.Shell.Settings;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace UI.Shell.Settings
{
    [Export(typeof(IStartupHook))]
    [Export(typeof(ISettingsContainer))]
    public class DarkModeHandler: IStartupHook, ISettingsContainer
    {
        [Import] private Forms.Shell _shell;
        [ImportMany] private IEnumerable<Lazy<IDialog>> _dialogs;
        private readonly DarkModeHandler _instance;
        private readonly List<IDialog> _components;

        private bool _useDarkMode = false;
        public string Name => "DialogRegister";

        public bool ValuesLoaded { get; private set; } = false;

        public DarkModeHandler()
        {
            _instance = this;
            _components = new List<IDialog>();
        }

        public async Task OnStartup()
        {
            // Register the exported dialogs
            foreach (var export in _dialogs)
            {
                _components.Add(export.Value);
            }
        }
        private void UseDarkMode()
        {
            Oy.Publish<bool>("Theme:Changed", _useDarkMode);
            if (_shell.InvokeRequired)
                _shell.Invoke(new Action(() =>
                    ColorControlsRecursively(_shell, _useDarkMode)
                ));
            else
                ColorControlsRecursively(_shell, _useDarkMode);

            foreach (var component in _components)
            {
                ColorControlsRecursively((ContainerControl)component, _useDarkMode);
            }
        }
        public static void ColorControlsRecursively(Control control, bool darkMode)
        {
            foreach (Control childControl in control.Controls)
            {
                ColorControlsRecursively(childControl, darkMode);
            }
            if (control is Form form)
            {
                if (form.InvokeRequired)
                {
                    form.InvokeLater(new Action(() =>
                    {
                        DarkMode(form.Handle, darkMode);
                        if (control is IDialog)
                            ((IDialog)control).UseDarkTheme(darkMode);
                    }));
                }
                else
                {
                    DarkMode(form.Handle, darkMode);
                    if (control is IDialog)
                        ((IDialog)control).UseDarkTheme(darkMode);
                }
            }
            if (control is Button button)
            {
                control.BackColor = darkMode ? SystemColors.WindowFrame : SystemColors.ControlLight;
                control.ForeColor = darkMode ? SystemColors.ButtonFace : Color.Black;
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = darkMode ? SystemColors.ButtonShadow : SystemColors.ControlDarkDark;
            }
            else if (control is TreeView || control is ListView || control is TextBox)
            {
                control.BackColor = darkMode ? SystemColors.ControlDark : SystemColors.Window;
                control.ForeColor = darkMode ? SystemColors.WindowText : Color.Black;
            }
            else
            {
                control.BackColor = darkMode ? Color.FromArgb(50, 50, 50) : Control.DefaultBackColor;
                control.ForeColor = darkMode ? Control.DefaultBackColor : Color.Black;
            }
        }
        private static void DarkMode(IntPtr handle, bool dark)
        {
            var attribute = DWMWA_USE_IMMERSIVE_DARK_MODE;

            int useImmersiveDarkMode = dark ? 1 : 0;


            DwmSetWindowAttribute(handle, (int)attribute, ref useImmersiveDarkMode, sizeof(int));
        }
        public IEnumerable<SettingKey> GetKeys()
        {
            yield return new SettingKey("Interface", "UseDarkMode", typeof(Boolean));
        }

        public void LoadValues(ISettingsStore store)
        {

            _useDarkMode = store.Get<Boolean>("UseDarkMode");
            UseDarkMode();
            ValuesLoaded = true;

        }

        public void StoreValues(ISettingsStore store)
        {
            store.Set("UseDarkMode", _useDarkMode);
        }
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;

    }
}
