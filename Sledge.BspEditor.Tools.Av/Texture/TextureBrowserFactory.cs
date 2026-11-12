using System.ComponentModel.Composition;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Tools.Texture;

namespace Sledge.BspEditor.Tools.Texture;

[Export(typeof(ITextureBrowserFactory))]
internal sealed class TextureBrowserFactory : ITextureBrowserFactory
{
    public ITextureBrowser Create(MapDocument document) => new TextureBrowser(document);
}
