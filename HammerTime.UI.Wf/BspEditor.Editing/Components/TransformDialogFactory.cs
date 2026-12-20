using Sledge.BspEditor.Editing.DialogApi;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components;
using Sledge.DataStructures.Geometric;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Editing.Components
{
    [Export(typeof(ITransformDialogFactory))]
    internal class TransformDialogFactory : ITransformDialogFactory
    {
        public ITransformDialog Create(Box box)
        {
            return new TransformDialog(box);
        }
    }
}
