using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;

namespace Sledge.BspEditor.Environment.Controls
{
    [Export(typeof(IEnvironmentSelectionFormFactory))]
    internal class EnvironmentSelectionFormFactory : IEnvironmentSelectionFormFactory
    {
        public IEnvironmentSelection Create(IEnumerable<SerialisedEnvironment> environments)
        {
            return new EnvironmentSelectionForm(environments.ToList());
        }
    }
}
