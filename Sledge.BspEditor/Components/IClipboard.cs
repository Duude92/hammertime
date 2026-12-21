using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Components
{
    public interface IClipboard
    {
        bool ContainsText();
        string GetText();
        void SetText(string contents);
    }
}
