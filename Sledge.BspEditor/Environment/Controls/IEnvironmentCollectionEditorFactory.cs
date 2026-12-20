using Sledge.Common.Shell.Settings;
using System.Collections.Generic;

namespace Sledge.BspEditor.Environment.Controls
{
    public interface IEnvironmentCollectionEditorFactory
    {
        public ISettingEditor Create(IEnumerable<IEnvironmentFactory> environments, IEnumerable<IEnvironmentEditorFactory> editorFactories);
    }
}
