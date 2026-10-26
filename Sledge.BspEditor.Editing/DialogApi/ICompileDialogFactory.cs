using Sledge.BspEditor.Editing.Components.Compile.Profiles;
using Sledge.BspEditor.Editing.Components.Compile.Specification;

namespace Sledge.BspEditor.Editing.DialogApi
{
    public interface ICompileDialogFactory
    {
        ICompileDialog Create(CompileSpecification spec, BuildProfileRegister register);
    }
}
