using Avalonia.Controls;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Properties;
using Sledge.BspEditor.Editing.Components.Properties;

namespace UI.BspEditor.Editing.Components.Properties
{
    public interface IAvaloniaObjectPropertyEditorTab : IObjectPropertyEditorTab
    {
        /// <summary>
        /// The actual control of the editor tab
        /// </summary>
        Control Control { get; }
    }
    public interface IAvaloniaObjectPropertyEditor : IObjectPropertyEditor
    {
        /// <summary>
        /// The actual control of the editor tab
        /// </summary>
        Control Control { get; }
    }
}
