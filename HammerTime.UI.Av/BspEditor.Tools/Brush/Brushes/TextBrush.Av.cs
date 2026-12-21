using System;
using Sledge.BspEditor.Tools.Brush;
using Sledge.BspEditor.Tools;
using UI.Common;
using UI.BspEditor.Tools.Brush.Brushes.Controls;
using UI.BspEditor.Tools.Brush.Brushes;
using Sledge.BspEditor.Tools.Brush.Brushes;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using Poly2Tri;
using Poly2Tri.Triangulation.Polygon;
using SkiaSharp;
using Sledge.BspEditor.Primitives;
using Sledge.BspEditor.Primitives.MapObjectData;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.BspEditor.Tools.Brush.Brushes.Controls;
using Sledge.Common;
using Sledge.Common.Shell.Components;
using Sledge.Common.Shell.Hooks;
using Sledge.Common.Translations;
using Sledge.DataStructures.Geometric;
using Plane = Sledge.DataStructures.Geometric.Plane;
using Polygon = Poly2Tri.Triangulation.Polygon.Polygon;

namespace UI.BspEditor.Tools.Brush.Brushes
{
    [Export(typeof(IBrush))]
    [Export(typeof(IInitialiseHook))]
    [OrderHint("T")]
    [AutoTranslate]
    public class TextBrush : IBrush, IInitialiseHook
    {
        private FontChooserControl _fontChooser;
        private NumericControl _flattenFactor;
        private TextControl _text;
        
        public string Font { get; set; }
        public string AliasingFactor { get; set; }
        public string Text { get; set; }
        public string EnteredText { get; set; }

        public Task OnInitialise()
        {
            _fontChooser = new FontChooserControl(this) { LabelText = Font };
            _flattenFactor = new NumericControl(this) { LabelText = AliasingFactor, Minimum = 0.1m, Maximum = 10m, Value = 1, Precision = 1, Increment = 0.1m };
            _text = new TextControl(this) { EnteredText = EnteredText, LabelText = Text };
            return Task.CompletedTask;
        }

        public string Name { get; set; } = "Text";
        public bool CanRound => true;

        public IEnumerable<IBrushControl> GetControls()
        {
            yield return _fontChooser;
            yield return _flattenFactor;
            yield return _text;
        }

        public IEnumerable<IMapObject> Create(UniqueNumberGenerator generator, Box box, string texture, int roundfloats)
        {
            var length = Math.Max(1, Math.Abs((int)box.Length));
            var height = box.Height;
            var flatten = Math.Max(0.1f, (float)_flattenFactor.GetValue());
            var text = _text.GetValue();
            if (string.IsNullOrEmpty(text)) yield break;

            var family = _fontChooser.GetFontFamily();
            using var typeface = SKTypeface.FromFamilyName(family?.Name) ?? SKTypeface.Default;
            using var paint = new SKPaint
            {
                Typeface = typeface,
                TextSize = length,
                IsAntialias = true
            };

            var metrics = paint.FontMetrics;
            var baselineOffset = -metrics.Ascent;

            var set = new List<Polygon>();
            var xOffset = box.Start.X;
            var yOffset = box.End.Y;

            foreach (var c in text)
            {
                var ch = c.ToString(CultureInfo.InvariantCulture);
                var advance = paint.MeasureText(ch);

                using (var path = paint.GetTextPath(ch, 0, baselineOffset))
                {
                    var polygons = FlattenPathToPolygons(path, flatten, xOffset, yOffset);

                    var tri = new List<Polygon>();
                    Polygon polygon = null;
                    foreach (var p in polygons)
                    {
                        if (polygon == null)
                        {
                            polygon = p;
                            tri.Add(p);
                        }
                        else if (p.CalculateWindingOrder() != polygon.CalculateWindingOrder())
                        {
                            polygon.AddHole(p);
                        }
                        else
                        {
                            polygon = p;
                            tri.Add(p);
                        }
                    }

                    foreach (var pp in tri)
                    {
                        try
                        {
                            P2T.Triangulate(pp);
                            set.Add(pp);
                        }
                        catch
                        {
                            // Ignore un-triangulatable glyphs/contours
                        }
                    }
                }

                xOffset += advance;
            }

            var zOffset = box.Start.Z;

            foreach (var polygon in set)
            {
                foreach (var t in polygon.Triangles)
                {
                    var points = t.Points.Select(x => new Vector3((float)x.X, (float)x.Y, zOffset).Round(roundfloats)).ToList();
                    if (points.Count < 3) continue;

                    var e1 = points[1] - points[0];
                    var e2 = points[2] - points[0];
                    if (Vector3.Cross(e1, e2).LengthSquared() < 1e-6f) continue;

                    var faces = new List<Vector3[]>();

                    // Add the vertical faces
                    var z = new Vector3(0, 0, height).Round(roundfloats);
                    for (var j = 0; j < points.Count; j++)
                    {
                        var next = (j + 1) % points.Count;
                        faces.Add(new[] { points[j], points[j] + z, points[next] + z, points[next] });
                    }
                    // Add the top and bottom faces
                    faces.Add(points.ToArray());
                    faces.Add(points.Select(x => x + z).Reverse().ToArray());

                    var solid = new Solid(generator.Next("MapObject"));
                    solid.Data.Add(new ObjectColor(Colour.GetRandomBrushColour()));

                    foreach (var arr in faces)
                    {
                        var face = new Face(generator.Next("Face"))
                        {
                            Plane = new Plane(arr[0], arr[1], arr[2]),
                            Texture = { Name = texture }
                        };
                        face.Vertices.AddRange(arr.Select(x => x.Round(roundfloats)));
                        solid.Data.Add(face);
                    }
                    solid.DescendantsChanged();
                    yield return solid;
                }
            }
        }

        private static List<Polygon> FlattenPathToPolygons(SKPath path, float tolerance, float xOffset, float yOffset)
        {
            var polygons = new List<Polygon>();
            var contour = new List<SKPoint>();
            var pts = new SKPoint[4];

            void CommitContour()
            {
                if (contour.Count >= 2 && (contour[^1] - contour[0]).LengthSquared < 1e-4f)
                {
                    contour.RemoveAt(contour.Count - 1);
                }

                if (contour.Count >= 3)
                {
                    var polyPts = new List<PolygonPoint>(contour.Count);
                    foreach (var pt in contour)
                    {
                        var pp = new PolygonPoint(pt.X + xOffset, -pt.Y + yOffset);
                        if (polyPts.Count == 0 ||
                            Math.Abs(pp.X - polyPts[^1].X) > 1e-4 ||
                            Math.Abs(pp.Y - polyPts[^1].Y) > 1e-4)
                        {
                            polyPts.Add(pp);
                        }
                    }

                    if (polyPts.Count >= 3 && tolerance > 1.0f)
                    {
                        polyPts = SimplifyContour(polyPts, (tolerance - 1.0f) * 0.5);
                    }

                    if (polyPts.Count >= 3)
                    {
                        polygons.Add(new Polygon(polyPts));
                    }
                }
                contour.Clear();
            }

            using var iterator = path.CreateRawIterator();
            SKPathVerb verb;
            while ((verb = iterator.Next(pts)) != SKPathVerb.Done)
            {
                switch (verb)
                {
                    case SKPathVerb.Move:
                        CommitContour();
                        contour.Add(pts[0]);
                        break;
                    case SKPathVerb.Line:
                        contour.Add(pts[1]);
                        break;
                    case SKPathVerb.Quad:
                        FlattenQuad(pts[0], pts[1], pts[2], tolerance, contour, 0);
                        break;
                    case SKPathVerb.Conic:
                        FlattenConic(pts[0], pts[1], pts[2], iterator.ConicWeight(), tolerance, contour);
                        break;
                    case SKPathVerb.Cubic:
                        FlattenCubic(pts[0], pts[1], pts[2], pts[3], tolerance, contour, 0);
                        break;
                    case SKPathVerb.Close:
                        CommitContour();
                        break;
                }
            }

            CommitContour();
            return polygons;
        }

        private static void FlattenQuad(SKPoint p0, SKPoint p1, SKPoint p2, float tolerance, List<SKPoint> output, int depth)
        {
            if (depth >= 8 || PointToLineDistanceSq(p1, p0, p2) <= tolerance * tolerance)
            {
                output.Add(p2);
                return;
            }

            var p01 = Midpoint(p0, p1);
            var p12 = Midpoint(p1, p2);
            var p012 = Midpoint(p01, p12);
            FlattenQuad(p0, p01, p012, tolerance, output, depth + 1);
            FlattenQuad(p012, p12, p2, tolerance, output, depth + 1);
        }

        private static void FlattenCubic(SKPoint p0, SKPoint p1, SKPoint p2, SKPoint p3, float tolerance, List<SKPoint> output, int depth)
        {
            var tolSq = tolerance * tolerance;
            if (depth >= 8 || (PointToLineDistanceSq(p1, p0, p3) <= tolSq && PointToLineDistanceSq(p2, p0, p3) <= tolSq))
            {
                output.Add(p3);
                return;
            }

            var p01 = Midpoint(p0, p1);
            var p12 = Midpoint(p1, p2);
            var p23 = Midpoint(p2, p3);
            var p012 = Midpoint(p01, p12);
            var p123 = Midpoint(p12, p23);
            var p0123 = Midpoint(p012, p123);
            FlattenCubic(p0, p01, p012, p0123, tolerance, output, depth + 1);
            FlattenCubic(p0123, p123, p23, p3, tolerance, output, depth + 1);
        }

        private static void FlattenConic(SKPoint p0, SKPoint p1, SKPoint p2, float weight, float tolerance, List<SKPoint> output)
        {
            var approxLen = (p1 - p0).Length + (p2 - p1).Length;
            var steps = Math.Clamp((int)Math.Ceiling(approxLen / Math.Max(0.5f, tolerance * 4f)), 2, 16);
            for (var i = 1; i <= steps; i++)
            {
                var t = i / (float)steps;
                var inv = 1f - t;
                var denom = inv * inv + 2f * weight * inv * t + t * t;
                var x = (inv * inv * p0.X + 2f * weight * inv * t * p1.X + t * t * p2.X) / denom;
                var y = (inv * inv * p0.Y + 2f * weight * inv * t * p1.Y + t * t * p2.Y) / denom;
                output.Add(new SKPoint(x, y));
            }
        }

        private static List<PolygonPoint> SimplifyContour(List<PolygonPoint> points, double epsilon)
        {
            if (points.Count <= 3 || epsilon <= 0) return points;

            var epsSq = epsilon * epsilon;
            var result = new List<PolygonPoint>(points.Count) { points[0] };
            for (var i = 1; i < points.Count - 1; i++)
            {
                var prev = result[^1];
                var curr = points[i];
                var next = points[i + 1];
                if (PointToLineDistanceSq(
                        new SKPoint((float)curr.X, (float)curr.Y),
                        new SKPoint((float)prev.X, (float)prev.Y),
                        new SKPoint((float)next.X, (float)next.Y)) > epsSq)
                {
                    result.Add(curr);
                }
            }
            result.Add(points[^1]);
            return result.Count >= 3 ? result : points;
        }

        private static SKPoint Midpoint(SKPoint a, SKPoint b) => new((a.X + b.X) * 0.5f, (a.Y + b.Y) * 0.5f);

        private static float PointToLineDistanceSq(SKPoint p, SKPoint a, SKPoint b)
        {
            var dx = b.X - a.X;
            var dy = b.Y - a.Y;
            var lenSq = dx * dx + dy * dy;
            if (lenSq < 1e-6f)
            {
                var px = p.X - a.X;
                var py = p.Y - a.Y;
                return px * px + py * py;
            }
            var cross = (p.X - a.X) * dy - (p.Y - a.Y) * dx;
            return (cross * cross) / lenSq;
        }
    }
}
