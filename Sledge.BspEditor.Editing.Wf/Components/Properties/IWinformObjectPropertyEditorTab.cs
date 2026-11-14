using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sledge.BspEditor.Editing.Components.Properties
{
    public interface IWinformObjectPropertyEditorTab : IObjectPropertyEditorTab
    {
        /// <summary>
        /// The actual control of the editor tab
        /// </summary>
        Control Control { get; }
    }
    public interface IWinformObjectPropertyEditor : IObjectPropertyEditor
    {
        /// <summary>
        /// The actual control of the editor tab
        /// </summary>
        Control Control { get; }
    }
}
