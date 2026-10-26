using Sledge.BspEditor.Compile;
using Sledge.Shell;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sledge.BspEditor.Editing.DialogApi
{
    public interface ICompileDialog : IForm
    {
        public IEnumerable<BatchArgument> SelectedBatchArguments { get; }
    }
}
