using System.ComponentModel.Composition;
using Sledge.BspEditor.Tools;
using UI.BspEditor.Tools.Texture;
using Sledge.BspEditor.Documents;
using Sledge.BspEditor.Tools.Texture;

namespace UI.BspEditor.Tools.Texture;

[Export(typeof(ITextureBrowserFactory))]
internal sealed class TextureBrowserFactory : ITextureBrowserFactory
{
    public ITextureBrowser Create(MapDocument document) => new TextureBrowser(document);
}
