using System.ComponentModel.Composition;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Compile;
using Sledge.BspEditor.Editing.DialogApi;
using Sledge.BspEditor.Editing.Components.Compile.Profiles;
using Sledge.BspEditor.Editing.Components.Compile.Specification;

namespace UI.BspEditor.Editing.Components.Compile;

[Export(typeof(ICompileDialogFactory))]
internal sealed class CompileDialogFactory : ICompileDialogFactory
{
    public ICompileDialog Create(CompileSpecification spec, BuildProfileRegister register)
    {
        return new CompileDialog(spec, register);
    }
}
