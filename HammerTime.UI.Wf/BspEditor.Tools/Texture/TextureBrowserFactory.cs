using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Tools;
using UI.BspEditor.Tools.Texture;
using Sledge.BspEditor.Tools.Texture;
using System.ComponentModel.Composition;

namespace UI.BspEditor.Tools.Texture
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
