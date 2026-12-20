using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sledge.BspEditor.Controls.Layout
{
    public interface IMapDocumentControlWindowConfiguration
    {
        public Rectangle Size { get; set; }
        public int WindowID { get; set; }
        public bool Maximised { get; set; }
        public TableSplitConfiguration Configuration { get; set; }


    }
}
