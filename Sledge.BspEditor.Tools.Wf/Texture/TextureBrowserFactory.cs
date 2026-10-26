using Sledge.BspEditor.Documents;
using System;
using System.Collections.Generic;
using System.Composition;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.Texture
{
    [Export(typeof(ITextureBrowserFactory))]
    internal class TextureBrowserFactory : ITextureBrowserFactory
    {
        public ITextureBrowser Create(MapDocument document)
        {
            return new TextureBrowser(document);
        }
    }
}
