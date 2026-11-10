using Avalonia.Controls;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Environment.Controls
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
