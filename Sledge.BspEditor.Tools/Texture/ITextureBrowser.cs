using Sledge.Common.Translations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Sledge.BspEditor.Tools.Texture
{
    public interface ITextureBrowser
    {
        public Task Initialise(ITranslationStringProvider translation);
        public DialogResult ShowDialog();
        public string SelectedTexture { get; set; }
        public void SetTextureList(IEnumerable<string> items);
        public void SetSelectedTextures(IEnumerable<string> items);

    }
}
