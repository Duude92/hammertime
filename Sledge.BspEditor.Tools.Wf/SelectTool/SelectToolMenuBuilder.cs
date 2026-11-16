using Sledge.BspEditor.Rendering.Viewport;
using Sledge.Formats.Bsp.Lumps;
using Sledge.Rendering.Cameras;
using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Media.Media3D;
using static System.Windows.Forms.AxHost;

namespace Sledge.BspEditor.Tools.SelectTool
{
    [Export(typeof(ISelectToolMenuBuilder))]
    internal class SelectToolMenuBuilder : ISelectToolMenuBuilder
    {
        public string Align { get; set; }
        public string Flip { get; set; }
        public string Rotate { get; set; }
        public string Left { get; set; }
        public string Right { get; set; }
        public string Top { get; set; }
        public string Bottom { get; set; }
        public string Vertically { get; set; }
        public string Horizontally { get; set; }
        public string Clockwise { get; set; }
        public string AntiClockwise { get; set; }

        public void Build(IMenuBuilder b, ICamera camera)
        {
            var f = camera.Flatten(new Vector3(1, 2, 3));
            var e = camera.Expand(f);
            var flat = new { X = (int)f.X, Y = (int)f.Y, Z = (int)f.Z };
            var expand = new { X = (int)e.X, Y = (int)e.Y, Z = (int)e.Z };

            var left = flat.X == 1 ? "AlignXMin" : (flat.X == 2 ? "AlignYMin" : "AlignZMin");
            var right = flat.X == 1 ? "AlignXMax" : (flat.X == 2 ? "AlignYMax" : "AlignZMax");
            var bottom = flat.Y == 1 ? "AlignXMin" : (flat.Y == 2 ? "AlignYMin" : "AlignZMin");
            var top = flat.Y == 1 ? "AlignXMax" : (flat.Y == 2 ? "AlignYMax" : "AlignZMax");

            var group = b.AddGroup(Align) as ToolStripMenuItem;

            var l = b.CreateCommandItem($"BspEditor:Tools:{left}") as ToolStripMenuItem;
            l.Text = Left;
            group.DropDownItems.Add(l);

            var r = b.CreateCommandItem($"BspEditor:Tools:{right}") as ToolStripMenuItem;
            r.Text = Right;
            group.DropDownItems.Add(r);

            var u = b.CreateCommandItem($"BspEditor:Tools:{top}") as ToolStripMenuItem;
            u.Text = Top;
            group.DropDownItems.Add(u);

            var d = b.CreateCommandItem($"BspEditor:Tools:{bottom}") as ToolStripMenuItem;
            d.Text = Bottom;
            group.DropDownItems.Add(d);

            var horizontal = flat.X == 1 ? "FlipX" : (flat.X == 2 ? "FlipY" : "FlipZ");
            var vertical = flat.Y == 2 ? "FlipY" : (flat.Y == 3 ? "FlipZ" : "FlipX");

            group = b.AddGroup(Flip) as ToolStripMenuItem;

            var h = b.CreateCommandItem($"BspEditor:Tools:{horizontal}") as ToolStripMenuItem;
            h.Text = Horizontally;
            group.DropDownItems.Add(h);

            var v = b.CreateCommandItem($"BspEditor:Tools:{vertical}") as ToolStripMenuItem;
            v.Text = Vertically;
            group.DropDownItems.Add(v);

            group = b.AddGroup(Rotate) as ToolStripMenuItem;

            var axis = expand.X == 0 ? Vector3.UnitX : (expand.Y == 0 ? -Vector3.UnitY : Vector3.UnitZ);

            var cw = b.CreateCommandItem("BspEditor:Tools:Rotate", new { Axis = axis, Angle = -90f }) as ToolStripMenuItem;
            cw.Text = Clockwise;
            group.DropDownItems.Add(cw);

            var acw = b.CreateCommandItem("BspEditor:Tools:Rotate", new { Axis = axis, Angle = 90f }) as ToolStripMenuItem;
            acw.Text = AntiClockwise;
            group.DropDownItems.Add(acw);
        }


    }
}
