using System.ComponentModel.Composition;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components;
using Sledge.BspEditor.Editing.DialogApi;
using Sledge.DataStructures.Geometric;

namespace UI.BspEditor.Editing.Components;

[Export(typeof(ITransformDialogFactory))]
internal sealed class TransformDialogFactory : ITransformDialogFactory
{
    public ITransformDialog Create(Box box) => new TransformDialog(box);
}
