using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Sledge.QuickForms;

namespace Sledge.QuickForms
{
    /// <summary>WinForms implementation of the UI-independent QuickForms factory.</summary>
    public sealed class QuickFormFactoryAdapter : IQuickFormFactory
    {
        public IQuickForm Create(string title) => new QuickFormAdapter(new QuickForm(title));

        private sealed class QuickFormAdapter : IQuickForm
        {
            private readonly QuickForm _form;
            public QuickFormAdapter(QuickForm form) => _form = form;
            public bool UseShortcutKeys { get => _form.UseShortcutKeys; set => _form.UseShortcutKeys = value; }
            public int Width { get => _form.Width; set => _form.Width = value; }
            public IQuickForm TextBox(string name, string text, string value = "") { _form.TextBox(name, text, value); return this; }
            public IQuickForm Browse(string name, string text, string filter) { _form.Browse(name, text, filter); return this; }
            public IQuickForm Label(string text) { _form.Label(text); return this; }
            public IQuickForm NumericUpDown(string name, string text, int min, int max, int decimals, decimal value = 0) { _form.NumericUpDown(name, text, min, max, decimals, value); return this; }
            public IQuickForm ComboBox(string name, string text, IEnumerable<object> items) { _form.ComboBox(name, text, items); return this; }
            public IQuickForm CheckBox(string name, string text, bool value = false) { _form.CheckBox(name, text, value); return this; }
            public IQuickForm OkCancel(string okText, string cancelText) { _form.OkCancel(okText, cancelText); return this; }
            public IQuickForm DialogButtons(params (string, QuickFormDialogResult)[] buttons)
            {
                _form.DialogButtons(buttons.Select(x => (x.Item1, ToForms(x.Item2))).ToArray());
                return this;
            }
            public async Task<QuickFormDialogResult> ShowDialogAsync() => FromForms(await _form.ShowDialogAsync());
            public string String(string name) => _form.String(name);
            public decimal Decimal(string name) => _form.Decimal(name);
            public bool Bool(string name) => _form.Bool(name);
            public object Object(string name) => _form.Object(name);
            public Dictionary<string, object> GetValues() => _form.GetValues();
            public void Dispose() => _form.Dispose();
            private static System.Windows.Forms.DialogResult ToForms(QuickFormDialogResult value) => (System.Windows.Forms.DialogResult)Enum.Parse(typeof(System.Windows.Forms.DialogResult), value.ToString());
            private static QuickFormDialogResult FromForms(System.Windows.Forms.DialogResult value) => Enum.TryParse(value.ToString(), out QuickFormDialogResult result) ? result : QuickFormDialogResult.None;
        }
    }
}
