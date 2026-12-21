using Sledge.BspEditor.Documents;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Editing.Components.Visgroup
{
    public interface IVisgroupEditFormFactory
    {
        IVisgroupEditForm Create(MapDocument document);
    }
}
