using System;
using System.Collections.Generic;
using System.ComponentModel.Composition;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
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

namespace Sledge.BspEditor.Tools.Brush.Brushes
{
    [Export(typeof(IBrush))]
    [Export(typeof(IInitialiseHook))]
    [OrderHint("H")]
    [AutoTranslate]
    public class ArchBrush : IBrush, IInitialiseHook
    {
        private INumericControl _numSides;
        private INumericControl _wallWidth;
        private INumericControl _arc;
        private INumericControl _startAngle;
        private INumericControl _addHeight;
        private IBooleanControl _curvedRamp;
        private INumericControl _tiltAngle;
        private IBooleanControl _tiltInterp;

        private const decimal Atan2 = 63.4m;

        public string NumberOfSides { get; set; }
        public string WallWidth { get; set; }
        public string Arc { get; set; }
        public string StartAngle { get; set; }
        public string AddHeight { get; set; }
        public string CurvedRamp { get; set; }
        public string TiltAngle { get; set; }
        public string TiltInterpolation { get; set; }

        [Import] private IBrushControlFactory _brushControlFactory = null;

        public async Task OnInitialise()
        {
            _numSides = _brushControlFactory.Create<INumericControl>(this, c => c.LabelText = NumberOfSides);
            _wallWidth = _brushControlFactory.Create<INumericControl>(this, c => { c.LabelText = WallWidth; c.Minimum = 1; c.Maximum = 1024; c.Value = 32; c.Precision = 1; });
            _arc = _brushControlFactory.Create<INumericControl>(this, c => {c.LabelText = Arc; c.Minimum = 1; c.Maximum = 360 * 4; c.Value = 360; });
            _startAngle = _brushControlFactory.Create<INumericControl>(this, c => { c.LabelText = StartAngle; c.Minimum = 0; c.Maximum = 359; c.Value = 0; });
            _addHeight = _brushControlFactory.Create<INumericControl>(this, c => { c.LabelText = AddHeight; c.Minimum = -1024; c.Maximum = 1024; c.Value = 0; c.Precision = 1; });
            _curvedRamp = _brushControlFactory.Create<IBooleanControl>(this, c => { c.LabelText = CurvedRamp; c.Checked = false; });
            _tiltAngle = _brushControlFactory.Create<INumericControl>(this, c => { c.LabelText = TiltAngle; c.Minimum = -Atan2; c.Maximum = Atan2; c.Value = 0; c.Enabled = false; c.Precision = 1; });
            _tiltInterp = _brushControlFactory.Create<IBooleanControl>(this, c => { c.LabelText = TiltInterpolation; c.Checked = false; c.Enabled = false; });

            _curvedRamp.ValuesChanged += (s, b) => _tiltAngle.Enabled = _tiltInterp.Enabled = _curvedRamp.GetValue();
        }

        public string Name { get; set; } = "Arch";
        public bool CanRound => true;

        public IEnumerable<IBrushControl> GetControls()
        {
            yield return _numSides;
            yield return _wallWidth;
            yield return _arc;
            yield return _startAngle;
            yield return _addHeight;
            yield return _curvedRamp;
            yield return _tiltAngle;
            yield return _tiltInterp;
        }

        private Solid MakeSolid(UniqueNumberGenerator generator, IEnumerable<Vector3[]> faces, string texture, Color col)
        {
            var solid = new Solid(generator.Next("MapObject"));
            solid.Data.Add(new ObjectColor(col));
            foreach (var arr in faces)
            {
                var face = new Face(generator.Next("Face"))
                {
                    Plane = new Plane(arr[0], arr[1], arr[2]),
                    Texture = { Name = texture }
                };
                face.Vertices.AddRange(arr);
                solid.Data.Add(face);
            }
            solid.DescendantsChanged();
            return solid;
        }

        public IEnumerable<IMapObject> Create(UniqueNumberGenerator generator, Box box, string texture, int roundDecimals)
        {
            var numSides = (int)_numSides.GetValue();
            if (numSides < 3) yield break;
            var wallWidth = (float) _wallWidth.GetValue();
            if (wallWidth < 1) yield break;
            var arc = (float) _arc.GetValue();
            if (arc < 1) yield break;
            var startAngle = (float) _startAngle.GetValue();
            if (startAngle < 0 || startAngle > 359) yield break;
            var addHeight = (float) _addHeight.GetValue();
            var curvedRamp = _curvedRamp.GetValue();
            var tiltAngle = curvedRamp ? (float) _tiltAngle.GetValue() : 0;
            if (Math.Abs(Math.Abs(tiltAngle % 180) - 90) < 0.001f) yield break;
            var tiltInterp = curvedRamp && _tiltInterp.GetValue();
            
            // Very similar to the pipe brush, except with options for start angle, arc, height and tilt
            var width = box.Width;
            var length = box.Length;
            var height = box.Height;

            var majorOut = width / 2;
            var majorIn = majorOut - wallWidth;
            var minorOut = length / 2;
            var minorIn = minorOut - wallWidth;

            var start = (float) MathHelper.DegreesToRadians(startAngle);
            var tilt = (float) MathHelper.DegreesToRadians(tiltAngle);
            var angle = (float) MathHelper.DegreesToRadians(arc) / numSides;

            // Calculate the coordinates of the inner and outer ellipses' points
            var outer = new Vector3[numSides + 1];
            var inner = new Vector3[numSides + 1];
            for (var i = 0; i < numSides + 1; i++)
            {
                var a = start + i * angle;
                var h = i * addHeight;
                var interp = tiltInterp ? (float) Math.Cos(Math.PI / numSides * (i - numSides / 2f)) : 1;
                var tiltHeight = wallWidth / 2 * interp * (float) Math.Tan(tilt);
                
                var xval = box.Center.X + majorOut * (float) Math.Cos(a);
                var yval = box.Center.Y + minorOut * (float) Math.Sin(a);
                var zval = box.Start.Z + (curvedRamp ? h + tiltHeight : 0);
                outer[i] = new Vector3(xval, yval, zval).Round(roundDecimals);

                xval = box.Center.X + majorIn * (float) Math.Cos(a);
                yval = box.Center.Y + minorIn * (float) Math.Sin(a);
                zval = box.Start.Z + (curvedRamp ? h - tiltHeight : 0);
                inner[i] = new Vector3(xval, yval, zval).Round(roundDecimals);
            }

            // Create the solids
            var colour = Colour.GetRandomBrushColour();
            var z = new Vector3(0, 0, height).Round(roundDecimals);
            for (var i = 0; i < numSides; i++)
            {
                var faces = new List<Vector3[]>();

                // Since we are triangulating/splitting each arch segment, we need to generate 2 brushes per side
                if (curvedRamp)
                {
                    // The splitting orientation depends on the curving direction of the arch
                    if (addHeight >= 0)
                    {
                        faces.Add(new[] { outer[i],       outer[i] + z,   outer[i+1] + z, outer[i+1] });
                        faces.Add(new[] { outer[i+1],     outer[i+1] + z, inner[i] + z,   inner[i]   });
                        faces.Add(new[] { inner[i],       inner[i] + z,   outer[i] + z,   outer[i]   });
                        faces.Add(new[] { outer[i] + z,   inner[i] + z,   outer[i+1] + z  });
                        faces.Add(new[] { outer[i+1],     inner[i],       outer[i]        });
                    }
                    else
                    {
                        faces.Add(new[] { inner[i+1],     inner[i+1] + z, inner[i] + z,   inner[i]   });
                        faces.Add(new[] { outer[i],       outer[i] + z,   inner[i+1] + z, inner[i+1] });
                        faces.Add(new[] { inner[i],       inner[i] + z,   outer[i] + z,   outer[i]   });
                        faces.Add(new[] { inner[i+1] + z, outer[i] + z,   inner[i] + z    });
                        faces.Add(new[] { inner[i],       outer[i],       inner[i+1]      });
                    }
                    yield return MakeSolid(generator, faces, texture, colour);

                    faces.Clear();

                    if (addHeight >= 0)
                    {
                        faces.Add(new[] { inner[i+1],     inner[i+1] + z, inner[i] + z,   inner[i]   });
                        faces.Add(new[] { inner[i],       inner[i] + z,   outer[i+1] + z, outer[i+1] });
                        faces.Add(new[] { outer[i+1],     outer[i+1] + z, inner[i+1] + z, inner[i+1] });
                        faces.Add(new[] { inner[i+1] + z, outer[i+1] + z, inner[i] + z    });
                        faces.Add(new[] { inner[i],       outer[i+1],     inner[i+1]      });
                    }
                    else
                    {
                        faces.Add(new[] { outer[i],       outer[i] + z,   outer[i+1] + z, outer[i+1] });
                        faces.Add(new[] { inner[i+1],     inner[i+1] + z, outer[i] + z,   outer[i]   });
                        faces.Add(new[] { outer[i+1],     outer[i+1] + z, inner[i+1] + z, inner[i+1] });
                        faces.Add(new[] { outer[i] + z,   inner[i+1] + z, outer[i+1] + z  });
                        faces.Add(new[] { outer[i+1],     inner[i+1],     outer[i]        });
                    }
                    yield return MakeSolid(generator, faces, texture, colour);
                }
                else
                {
                    var h = i * addHeight * Vector3.UnitZ;
                    faces.Add(new[] { outer[i],       outer[i] + z,   outer[i+1] + z, outer[i+1]   }.Select(x => x + h).ToArray());
                    faces.Add(new[] { inner[i+1],     inner[i+1] + z, inner[i] + z,   inner[i]     }.Select(x => x + h).ToArray());
                    faces.Add(new[] { outer[i+1],     outer[i+1] + z, inner[i+1] + z, inner[i+1]   }.Select(x => x + h).ToArray());
                    faces.Add(new[] { inner[i],       inner[i] + z,   outer[i] + z,   outer[i]     }.Select(x => x + h).ToArray());
                    faces.Add(new[] { inner[i+1] + z, outer[i+1] + z, outer[i] + z,   inner[i] + z }.Select(x => x + h).ToArray());
                    faces.Add(new[] { inner[i],       outer[i],       outer[i+1],     inner[i+1]   }.Select(x => x + h).ToArray());
                    yield return MakeSolid(generator, faces, texture, colour);
                }
            }
        }
    }
}
