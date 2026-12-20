using Sledge.BspEditor.Controls.Layout;
using System.Collections.Generic;

namespace Sledge.BspEditor.Components
{
    public interface IMapDocumentControlHost
    {
        public static IMapDocumentControlHost Instance { get; set; }

        public void SetConfigurations(IEnumerable<IMapDocumentControlWindowConfiguration> configurations);
        public IEnumerable<IMapDocumentControlWindowConfiguration> GetConfigurations();
        public IEnumerable<IMapDocumentControl> GetControls();
    }
}
