using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.IMessageBox
{
    public interface IMessageBoxFactory
    {
        public static IMessageBoxFactory Instance { get; protected set; }
        public static async Task<DialogResult> Show(string text, string caption = null, MessageBoxButtons? buttons = null, MessageBoxIcon? icon = null)
        {
            if (Instance == null) throw new InvalidOperationException("No IMessageBoxFactory instance has been set.");
            return await Instance.Create(text, caption, buttons, icon);
        }
        Task<DialogResult> Create(string text, string caption, MessageBoxButtons? buttons, MessageBoxIcon? icon);
    }
}
