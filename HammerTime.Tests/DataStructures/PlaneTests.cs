using System.Numerics;
using Sledge.DataStructures.Geometric;
using Plane = Sledge.DataStructures.Geometric.Plane;

namespace HammerTime.Tests.DataStructures;

public class PlaneTests
{
    [Fact]
    public void OnPlane_ClassifiesPointsCorrectly()
    {
        var plane = new Plane(Vector3.UnitZ, 10f);

        Assert.Equal(0, plane.OnPlane(new Vector3(5, -3, 10f)));
        Assert.Equal(1, plane.OnPlane(new Vector3(0, 0, 15f)));
        Assert.Equal(-1, plane.OnPlane(new Vector3(0, 0, 5f)));
    }

    [Fact]
    public void Project_MovesPointOntoPlane()
    {
        var plane = new Plane(Vector3.UnitZ, 4f);
        var projected = plane.Project(new Vector3(3, 7, 20));

        Assert.True(projected.EquivalentTo(new Vector3(3, 7, 4)));
        Assert.Equal(0f, plane.EvalAtPoint(projected), precision: 4);
    }

    [Fact]
    public void GetIntersectionPoint_IntersectingSegment_ReturnsPoint()
    {
        var plane = new Plane(Vector3.UnitZ, 0f);
        var line = new Line(new Vector3(2, 3, 10), new Vector3(2, 3, -10));

        var hit = plane.GetIntersectionPoint(line);

        Assert.NotNull(hit);
        Assert.True(hit!.Value.EquivalentTo(new Vector3(2, 3, 0)));
    }

    [Fact]
    public void GetIntersectionPoint_ParallelLine_ReturnsNull()
    {
        var plane = new Plane(Vector3.UnitZ, 0f);
        var line = new Line(new Vector3(0, 0, 5), new Vector3(10, 0, 5));

        Assert.Null(plane.GetIntersectionPoint(line));
    }

    [Fact]
    public void Intersect_ThreeOrthogonalPlanes_ReturnsCornerPoint()
    {
        var px = new Plane(Vector3.UnitX, 3f);
        var py = new Plane(Vector3.UnitY, 4f);
        var pz = new Plane(Vector3.UnitZ, 5f);

        var point = Plane.Intersect(px, py, pz);

        Assert.NotNull(point);
        Assert.True(point!.Value.EquivalentTo(new Vector3(3, 4, 5)));
    }

    [Fact]
    public void Intersect_ParallelPlanes_ReturnsNull()
    {
        var p1 = new Plane(Vector3.UnitZ, 0f);
        var p2 = new Plane(Vector3.UnitZ, 10f);
        var p3 = new Plane(Vector3.UnitX, 5f);

        Assert.Null(Plane.Intersect(p1, p2, p3));
    }

    [Theory]
    [InlineData(1, 0, 0, 1, 0, 0)]
    [InlineData(0, 1, 0, 0, 1, 0)]
    [InlineData(0, 0, 1, 0, 0, 1)]
    [InlineData(-0.8f, 0.2f, 0.1f, 1, 0, 0)]
    public void GetClosestAxisToNormal_ReturnsExpectedAxis(float nx, float ny, float nz, float ex, float ey, float ez)
    {
        var plane = new Plane(new Vector3(nx, ny, nz), Vector3.Zero);
        Assert.Equal(new Vector3(ex, ey, ez), plane.GetClosestAxisToNormal());
    }

    [Fact]
    public void Clone_And_Equality_WorkCorrectly()
    {
        var p1 = new Plane(Vector3.UnitZ, 12f);
        var p2 = p1.Clone();

        Assert.True(p1.EquivalentTo(p2));
        Assert.True(p1 == p2);
        Assert.False(p1 != p2);
        Assert.Equal(p1.GetHashCode(), p2.GetHashCode());
    }
}
