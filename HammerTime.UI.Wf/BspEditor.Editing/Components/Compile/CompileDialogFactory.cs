using Sledge.BspEditor.Editing.Components.Compile.Profiles;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Compile;
using Sledge.BspEditor.Editing.Components.Compile.Specification;
using Sledge.BspEditor.Editing.DialogApi;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UI.BspEditor.Editing.Components.Compile
{
    [Export(typeof(ICompileDialogFactory))]
    internal class CompileDialogFactory: ICompileDialogFactory
    {
        public ICompileDialog Create(CompileSpecification spec, BuildProfileRegister register)
        {
            return new CompileDialog(spec, register);
        }
    }
}
