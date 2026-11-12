using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Sledge.QuickForms
{
    /// <summary>UI-independent contract for a dynamically composed input dialog.</summary>
    public interface IQuickForm : IDisposable
    {
        bool UseShortcutKeys { get; set; }
        int Width { get; set; }
        IQuickForm TextBox(string name, string text, string value = "");
        IQuickForm Browse(string name, string text, string filter);
        IQuickForm Label(string text);
        IQuickForm NumericUpDown(string name, string text, int min, int max, int decimals, decimal value = 0);
        IQuickForm ComboBox(string name, string text, IEnumerable<object> items);
        IQuickForm CheckBox(string name, string text, bool value = false);
        IQuickForm OkCancel(string okText, string cancelText);
        IQuickForm DialogButtons(params (string, DialogResult)[] buttons);
        Task<DialogResult> ShowDialogAsync();
        string String(string name);
        decimal Decimal(string name);
        bool Bool(string name);
        object Object(string name);
        Dictionary<string, object> GetValues();
    }

    public enum QuickFormDialogResult { None, OK, Cancel, Yes, No }
}
