using Sledge.Common.Translations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Sledge.Common;

namespace Sledge.BspEditor.Tools.Texture
{
    public interface ITextureBrowser
    {
        public Task Initialise(ITranslationStringProvider translation);
        Task<DialogResult> ShowDialogAsync();
        public string SelectedTexture { get; set; }
        public void SetTextureList(IEnumerable<string> items);
        public void SetSelectedTextures(IEnumerable<string> items);

    }
}
