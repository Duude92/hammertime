using Sledge.Common.Shell.Settings;
using Sledge.BspEditor.Environment;
using UI.BspEditor.Environment.Controls;
using Sledge.BspEditor.Environment.Controls;
using System.Collections.Generic;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Environment.Controls
{
    [Export(typeof(IEnvironmentCollectionEditorFactory))]
    internal class EnvironmentCollectionEditorFactory : IEnvironmentCollectionEditorFactory
    {
        public ISettingEditor Create(IEnumerable<IEnvironmentFactory> environments, IEnumerable<IEnvironmentEditorFactory> editorFactories)
        {
            return new EnvironmentCollectionEditor(environments, editorFactories);
        }
    }
}
