using Sledge.DataStructures.Geometric;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Editing.DialogApi
{
    public interface ITransformDialogFactory
    {
        public ITransformDialog Create(Box box);
    }
}
