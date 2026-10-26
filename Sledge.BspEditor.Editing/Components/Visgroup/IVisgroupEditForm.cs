using Sledge.BspEditor.Documents;
using System.Collections.Generic;
using System.Windows.Forms;
using Vg = Sledge.BspEditor.Primitives.MapData.Visgroup;


namespace Sledge.BspEditor.Editing.Components.Visgroup
{
    public interface IVisgroupEditForm
    {
        public DialogResult ShowDialog();
        public void PopulateChangeLists(MapDocument doc, List<Vg> newVisgroups, List<Vg> changedVisgroups, List<Vg> deletedVisgroups);

    }
}
