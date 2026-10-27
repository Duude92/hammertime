using Sledge.BspEditor.Editing.DialogApi;
using Sledge.DataStructures.Geometric;
using System.ComponentModel.Composition;

namespace Sledge.BspEditor.Editing.Components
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
