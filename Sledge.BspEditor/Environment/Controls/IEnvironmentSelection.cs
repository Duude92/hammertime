using Sledge.Common;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Environment.Controls
{
    public interface IEnvironmentSelection
    {
        SerialisedEnvironment SelectedEnvironment { get; }

        Task<DialogResult> ShowDialogAsync();
    }
}
