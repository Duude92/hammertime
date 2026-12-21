using System.Numerics;
using Sledge.DataStructures.Geometric;
using Plane = Sledge.DataStructures.Geometric.Plane;

namespace HammerTime.Tests.DataStructures;

public class LineTests
{
    [Fact]
    public void Reverse_SwapsStartAndEnd()
    {
        var line = new Line(new Vector3(1, 2, 3), new Vector3(4, 5, 6));
        var reversed = line.Reverse();

        Assert.Equal(line.End, reversed.Start);
        Assert.Equal(line.Start, reversed.End);
        Assert.Equal(line, reversed);
        Assert.True(line.EquivalentTo(reversed));
    }

    [Fact]
    public void ClosestPoint_ClampsToSegmentEndpointsAndInterior()
    {
        var line = new Line(Vector3.Zero, new Vector3(10, 0, 0));

        Assert.Equal(Vector3.Zero, line.ClosestPoint(new Vector3(-5, 3, 0)));
        Assert.Equal(new Vector3(10, 0, 0), line.ClosestPoint(new Vector3(20, 4, 0)));
        Assert.True(line.ClosestPoint(new Vector3(4, 7, 0)).EquivalentTo(new Vector3(4, 0, 0)));
    }

    [Fact]
    public void ClosestPoint_ZeroLengthLine_ReturnsStart()
    {
        var point = new Vector3(3, 4, 5);
        var line = new Line(point, point);
        Assert.Equal(point, line.ClosestPoint(new Vector3(10, 10, 10)));
    }

    [Fact]
    public void ClassifyAgainstPlane_CoversAllClassifications()
    {
        var plane = new Plane(Vector3.UnitZ, 0f);

        Assert.Equal(PlaneClassification.OnPlane, new Line(new Vector3(0, 0, 0), new Vector3(5, 0, 0)).ClassifyAgainstPlane(plane));
        Assert.Equal(PlaneClassification.Front, new Line(new Vector3(0, 0, 2), new Vector3(0, 0, 5)).ClassifyAgainstPlane(plane));
        Assert.Equal(PlaneClassification.Back, new Line(new Vector3(0, 0, -2), new Vector3(0, 0, -5)).ClassifyAgainstPlane(plane));
        Assert.Equal(PlaneClassification.Spanning, new Line(new Vector3(0, 0, -5), new Vector3(0, 0, 5)).ClassifyAgainstPlane(plane));
    }
}
