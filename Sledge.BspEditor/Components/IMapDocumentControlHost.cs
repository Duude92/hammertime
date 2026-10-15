using Sledge.BspEditor.Controls.Layout;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Components
{
    public interface IMapDocumentControlHost
    {
        public static IMapDocumentControlHost Instance { get; }

        public void SetConfigurations(IEnumerable<IMapDocumentControlWindowConfiguration> configurations);
        public IEnumerable<IMapDocumentControlWindowConfiguration> GetConfigurations();


    }
}
