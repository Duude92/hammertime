using Sledge.BspEditor.Documents;
using System.ComponentModel.Composition;

namespace Sledge.BspEditor.Editing.Components.Visgroup
{
    [Export(typeof(IVisgroupEditFormFactory))]
    internal class VisgroupEditFormFactory: IVisgroupEditFormFactory
    {
        public IVisgroupEditForm Create(MapDocument document)
        {
            return new VisgroupEditForm(document);
        }
    }
}
