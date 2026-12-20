using System.Collections.Generic;
using UI.Common;
using UI.QuickForms;
using Sledge.QuickForms;
using System.Threading.Tasks;
using Sledge.Common;

namespace UI.QuickForms
{
    /// <summary>Avalonia implementation of the UI-independent QuickForms factory.</summary>
    public sealed class QuickFormFactoryAdapter : IQuickFormFactory
    {
        public IQuickForm Create(string title) => new QuickFormAdapter(new QuickForm(title));

        public IQuickForm Create(string title, QuickFormOptions options)
        {
            var form = Create(title);
            if (options != null)
            {
                form.UseShortcutKeys = options.UseShortcutKeys;
                if (options.Width.HasValue) form.Width = options.Width.Value;
            }
            return form;
        }

        private sealed class QuickFormAdapter : IQuickForm
        {
            private readonly QuickForm _form;

            public QuickFormAdapter(QuickForm form) => _form = form;

            public bool UseShortcutKeys
            {
                get => _form.UseShortcutKeys;
                set => _form.UseShortcutKeys = value;
            }

            public int Width
            {
                get => (int)_form.Width;
                set => _form.Width = value;
            }

            public IQuickForm TextBox(string name, string text, string value = "") { _form.TextBox(name, text, value); return this; }
            public IQuickForm Browse(string name, string text, string filter) { _form.Browse(name, text, filter); return this; }
            public IQuickForm Label(string text) { _form.Label(text); return this; }
            public IQuickForm NumericUpDown(string name, string text, int min, int max, int decimals, decimal value = 0) { _form.NumericUpDown(name, text, min, max, decimals, value); return this; }
            public IQuickForm ComboBox(string name, string text, IEnumerable<object> items) { _form.ComboBox(name, text, items); return this; }
            public IQuickForm CheckBox(string name, string text, bool value = false) { _form.CheckBox(name, text, value); return this; }
            public IQuickForm OkCancel(string okText, string cancelText) { _form.OkCancel(okText, cancelText); return this; }
            public IQuickForm DialogButtons(params (string, DialogResult)[] buttons) { _form.DialogButtons(buttons); return this; }
            public Task<DialogResult> ShowDialogAsync() => _form.ShowDialogAsync();
            public string String(string name) => _form.String(name);
            public decimal Decimal(string name) => _form.Decimal(name);
            public bool Bool(string name) => _form.Bool(name);
            public object Object(string name) => _form.Object(name);
            public Dictionary<string, object> GetValues() => _form.GetValues();
            public void Dispose() => _form.Dispose();
        }
    }
}
