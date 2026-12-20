using Sledge.BspEditor.Rendering.Viewport;
using Sledge.BspEditor.Tools;
using UI.BspEditor.Tools.Selection;
using UI.BspEditor.Rendering.Viewport;
using Sledge.BspEditor.Tools.Selection;
using Sledge.Rendering.Cameras;
using System.ComponentModel.Composition;
using System.Numerics;
using ToolStripMenuItem = Avalonia.Controls.MenuItem;

namespace UI.BspEditor.Tools.Selection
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
            l.Header = Left;
            group.Items.Add(l);

            var r = b.CreateCommandItem($"BspEditor:Tools:{right}") as ToolStripMenuItem;
            r.Header = Right;
            group.Items.Add(r);

            var u = b.CreateCommandItem($"BspEditor:Tools:{top}") as ToolStripMenuItem;
            u.Header = Top;
            group.Items.Add(u);

            var d = b.CreateCommandItem($"BspEditor:Tools:{bottom}") as ToolStripMenuItem;
            d.Header = Bottom;
            group.Items.Add(d);

            var horizontal = flat.X == 1 ? "FlipX" : (flat.X == 2 ? "FlipY" : "FlipZ");
            var vertical = flat.Y == 2 ? "FlipY" : (flat.Y == 3 ? "FlipZ" : "FlipX");

            group = b.AddGroup(Flip) as ToolStripMenuItem;

            var h = b.CreateCommandItem($"BspEditor:Tools:{horizontal}") as ToolStripMenuItem;
            h.Header = Horizontally;
            group.Items.Add(h);

            var v = b.CreateCommandItem($"BspEditor:Tools:{vertical}") as ToolStripMenuItem;
            v.Header = Vertically;
            group.Items.Add(v);

            group = b.AddGroup(Rotate) as ToolStripMenuItem;

            var axis = expand.X == 0 ? Vector3.UnitX : (expand.Y == 0 ? -Vector3.UnitY : Vector3.UnitZ);

            var cw = b.CreateCommandItem("BspEditor:Tools:Rotate", new { Axis = axis, Angle = -90f }) as ToolStripMenuItem;
            cw.Header = Clockwise;
            group.Items.Add(cw);

            var acw = b.CreateCommandItem("BspEditor:Tools:Rotate", new { Axis = axis, Angle = 90f }) as ToolStripMenuItem;
            acw.Header = AntiClockwise;
            group.Items.Add(acw);
        }


    }
}
