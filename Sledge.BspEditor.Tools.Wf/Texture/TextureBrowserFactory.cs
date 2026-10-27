using Sledge.BspEditor.Documents;
using System.ComponentModel.Composition;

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
