using Sledge.BspEditor.Documents;

namespace Sledge.BspEditor.Tools.Texture
{
    public interface ITextureBrowserFactory
    {
        public ITextureBrowser Create(MapDocument document);
    }
}
