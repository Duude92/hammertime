using Avalonia.Controls;
using Sledge.BspEditor.Environment;
using UI.BspEditor.Environment.Controls;
using Sledge.BspEditor.Environment.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UI.BspEditor.Environment.Controls
{
    [Export(typeof(IEnvironmentSelectionFormFactory))]
    internal class EnvironmentSelectionFormFactory : IEnvironmentSelectionFormFactory
    {
        public IEnvironmentSelection Create(IEnumerable<SerialisedEnvironment> environments)
        {
            return new EnvironmentSelectionForm(environments);
        }
    }
}
