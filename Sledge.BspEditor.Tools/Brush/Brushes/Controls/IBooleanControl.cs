using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.Brush.Brushes.Controls
{
    public interface IBooleanControl : IBrushControl
    {
        public bool Checked { get; set; }
        public string LabelText { get; set; }
        public bool Enabled { get; set; }
        public bool GetValue()
        {
            return Checked;
        }
    }
}
