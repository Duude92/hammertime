using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Editing;
using UI.BspEditor.Editing.Components.Visgroup;
using Sledge.BspEditor.Editing.Components.Visgroup;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Editing.Components.Visgroup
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
