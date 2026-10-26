using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Tools.Brush.Brushes.Controls
{
    public interface INumericControl : IBrushControl
    {
        public decimal Minimum { get; set; }
        public decimal Maximum { get; set; }
        public decimal Value { get; set; }
        public int Precision { get; set; }
        public string LabelText { get; set; }
        public bool Enabled { get; set; }
        public decimal GetValue()
        {
            return Value;
        }

    }
}
