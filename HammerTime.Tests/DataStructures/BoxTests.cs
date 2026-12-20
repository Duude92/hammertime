using System.Numerics;
using Sledge.DataStructures.Geometric;

namespace HammerTime.Tests.DataStructures;

public class BoxTests
{
    [Fact]
    public void Constructor_TwoUnorderedVectors_NormalisesStartAndEnd()
    {
        var box = new Box(new Vector3(10, -5, 8), new Vector3(-2, 15, 3));

        Assert.Equal(new Vector3(-2, -5, 3), box.Start);
        Assert.Equal(new Vector3(10, 15, 8), box.End);
        Assert.Equal(new Vector3(4, 5, 5.5f), box.Center);
        Assert.Equal(12f, box.Width);
        Assert.Equal(20f, box.Length);
        Assert.Equal(5f, box.Height);
        Assert.Equal(5f, box.SmallestDimension);
        Assert.Equal(20f, box.LargestDimension);
        Assert.Equal(new Vector3(12, 20, 5), box.Dimensions);
    }

    [Fact]
    public void Constructor_EmptyVectors_Throws()
    {
        Assert.Throws<Exception>(() => new Box(Array.Empty<Vector3>()));
        Assert.Throws<Exception>(() => new Box(Array.Empty<Box>()));
    }

    [Fact]
    public void Constructor_FromBoxes_ComputesEnclosingBounds()
    {
        var b1 = new Box(new Vector3(-10, 0, 0), new Vector3(5, 5, 5));
        var b2 = new Box(new Vector3(0, -8, 2), new Vector3(20, 3, 12));
        var enclosing = new Box(new[] { b1, b2 });

        Assert.Equal(new Vector3(-10, -8, 0), enclosing.Start);
        Assert.Equal(new Vector3(20, 5, 12), enclosing.End);
    }

    [Fact]
    public void IsEmpty_ZeroBox_ReturnsTrue()
    {
        Assert.True(Box.Empty.IsEmpty());
        Assert.False(new Box(Vector3.Zero, new Vector3(1, 0, 0)).IsEmpty());
    }

    [Fact]
    public void IntersectsWith_Box_ReturnsExpected()
    {
        var a = new Box(Vector3.Zero, new Vector3(10, 10, 10));
        var overlapping = new Box(new Vector3(5, 5, 5), new Vector3(15, 15, 15));
        var touching = new Box(new Vector3(10, 0, 0), new Vector3(20, 10, 10));
        var disjoint = new Box(new Vector3(20, 20, 20), new Vector3(30, 30, 30));

        Assert.True(a.IntersectsWith(overlapping));
        Assert.False(a.IntersectsWith(touching));
        Assert.False(a.IntersectsWith(disjoint));
    }

    [Fact]
    public void ContainedWithin_ReturnsExpected()
    {
        var outer = new Box(new Vector3(-10, -10, -10), new Vector3(10, 10, 10));
        var inner = new Box(new Vector3(-5, -5, -5), new Vector3(5, 5, 5));
        var partial = new Box(new Vector3(0, 0, 0), new Vector3(15, 5, 5));

        Assert.True(inner.ContainedWithin(outer));
        Assert.True(outer.ContainedWithin(outer));
        Assert.False(partial.ContainedWithin(outer));
    }

    [Fact]
    public void IntersectsWith_Line_ReturnsExpected()
    {
        var box = new Box(new Vector3(-5, -5, -5), new Vector3(5, 5, 5));
        var through = new Line(new Vector3(-20, 0, 0), new Vector3(20, 0, 0));
        var miss = new Line(new Vector3(-20, 10, 0), new Vector3(20, 10, 0));

        Assert.True(box.IntersectsWith(through));
        Assert.False(box.IntersectsWith(miss));
    }

    [Fact]
    public void Vector3IsInside_ReturnsExpected()
    {
        var box = new Box(Vector3.Zero, new Vector3(10, 10, 10));

        Assert.True(box.Vector3IsInside(new Vector3(5, 5, 5)));
        Assert.True(box.Vector3IsInside(Vector3.Zero));
        Assert.False(box.Vector3IsInside(new Vector3(11, 5, 5)));
    }

    [Fact]
    public void GeometryHelpers_ReturnExpectedCounts()
    {
        var box = new Box(Vector3.Zero, new Vector3(10, 10, 10));

        Assert.Equal(8, box.GetBoxPoints().Count());
        Assert.Equal(12, box.GetBoxLines().Count());
        Assert.Equal(6, box.GetBoxFaces().Length);
        Assert.Equal(6, box.GetBoxPlanes().Length);
        Assert.Equal(6, box.ToPolyhedron().Polygons.Count);
    }

    [Fact]
    public void Transform_And_Clone_WorkCorrectly()
    {
        var box = new Box(Vector3.Zero, new Vector3(10, 10, 10));
        var translated = box.Transform(Matrix4x4.CreateTranslation(5, -3, 2));

        Assert.Equal(new Vector3(5, -3, 2), translated.Start);
        Assert.Equal(new Vector3(15, 7, 12), translated.End);

        var clone = box.Clone();
        Assert.NotSame(box, clone);
        Assert.Equal(box.Start, clone.Start);
        Assert.Equal(box.End, clone.End);
    }
}
