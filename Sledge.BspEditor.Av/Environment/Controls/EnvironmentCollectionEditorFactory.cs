using Sledge.Common.Shell.Settings;
using System.Collections.Generic;
using System.ComponentModel.Composition;

namespace Sledge.BspEditor.Environment.Controls
{
    [Export(typeof(IEnvironmentCollectionEditorFactory))]
    internal class EnvironmentCollectionEditorFactory : IEnvironmentCollectionEditorFactory
    {
        public ISettingEditor Create(IEnumerable<IEnvironmentFactory> environments)
        {
            return new EnvironmentCollectionEditor(environments);
        }
    }
}
