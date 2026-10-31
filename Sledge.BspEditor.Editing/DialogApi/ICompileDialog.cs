using Sledge.BspEditor.Compile;
using Sledge.Common;
using System.Collections.Generic;

namespace Sledge.BspEditor.Editing.DialogApi
{
    public interface ICompileDialog : IControl
    {
        public IEnumerable<BatchArgument> SelectedBatchArguments { get; }
    }
}
