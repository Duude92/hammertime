using System.Numerics;
using Sledge.BspEditor.Primitives;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.BspEditor.Tools.Brush.Brushes;
using Sledge.DataStructures.Geometric;

namespace Sledge.BspEditor.Tools.Tests;

public class BrushTests
{
    [Fact]
    public void BlockBrush_Create_ProducesValidSixFaceSolid()
    {
        var brush = new BlockBrush();
        var ung = new UniqueNumberGenerator();
        var box = new Box(new Vector3(-32, -32, -32), new Vector3(32, 32, 32));

        var objects = brush.Create(ung, box, "BRICK", 0).ToList();

        Assert.Single(objects);
        var solid = Assert.IsType<Solid>(objects[0]);
        Assert.Equal(6, solid.Faces.Count());
        Assert.All(solid.Faces, f => Assert.Equal("BRICK", f.Texture.Name));
        Assert.Equal(box.Start, solid.BoundingBox.Start);
        Assert.Equal(box.End, solid.BoundingBox.End);
    }

    [Fact]
    public void WedgeBrush_Create_ProducesFiveFaceSolid()
    {
        var brush = new WedgeBrush();
        var ung = new UniqueNumberGenerator();
        var box = new Box(Vector3.Zero, new Vector3(64, 64, 64));

        var objects = brush.Create(ung, box, "CONCRETE", 0).ToList();

        Assert.Single(objects);
        var solid = Assert.IsType<Solid>(objects[0]);
        Assert.Equal(5, solid.Faces.Count());
        Assert.All(solid.Faces, f => Assert.Equal("CONCRETE", f.Texture.Name));
    }

    [Fact]
    public void PyramidBrush_Create_ProducesFiveFaceSolid()
    {
        var brush = new PyramidBrush();
        var ung = new UniqueNumberGenerator();
        var box = new Box(Vector3.Zero, new Vector3(64, 64, 64));

        var objects = brush.Create(ung, box, "STONE", 0).ToList();

        Assert.Single(objects);
        var solid = Assert.IsType<Solid>(objects[0]);
        Assert.Equal(5, solid.Faces.Count());
        Assert.All(solid.Faces, f => Assert.Equal("STONE", f.Texture.Name));
    }
}
