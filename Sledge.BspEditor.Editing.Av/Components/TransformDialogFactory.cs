using System.ComponentModel.Composition;
using Sledge.BspEditor.Editing.DialogApi;
using Sledge.DataStructures.Geometric;

namespace Sledge.BspEditor.Editing.Components;

[Export(typeof(ITransformDialogFactory))]
internal sealed class TransformDialogFactory : ITransformDialogFactory
{
    public ITransformDialog Create(Box box) => new TransformDialog(box);
}
