using Sledge.BspEditor.Documents;
using System.Collections.Generic;
using System.Threading.Tasks;
using Vg = Sledge.BspEditor.Primitives.MapData.Visgroup;


namespace Sledge.BspEditor.Editing.Components.Visgroup
{
    public interface IVisgroupEditForm
    {
        Task<Sledge.Common.DialogResult> ShowDialogAsync();
        public void PopulateChangeLists(MapDocument doc, List<Vg> newVisgroups, List<Vg> changedVisgroups, List<Vg> deletedVisgroups);

    }
}
