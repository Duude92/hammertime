using Sledge.BspEditor.Compile;
using Sledge.Common;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Editing.DialogApi
{
    public interface ICompileDialog : IForm
    {
        public IEnumerable<BatchArgument> SelectedBatchArguments { get; }
        Task<DialogResult> ShowDialogAsync();
    }
}
