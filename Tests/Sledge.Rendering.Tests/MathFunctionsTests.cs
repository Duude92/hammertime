using System.Numerics;
using Sledge.Rendering;

namespace Sledge.Rendering.Tests;

public class MathFunctionsTests
{
    [Fact]
    public void ProjectAndUnproject_RoundTripPointInFrontOfCamera()
    {
        var viewport = new[] { 0, 0, 800, 600 };
        var proj = Matrix4x4.CreatePerspectiveFieldOfView((float)(Math.PI / 2), 800f / 600f, 1f, 1000f);
        var view = Matrix4x4.CreateLookAt(new Vector3(0, 0, 100), Vector3.Zero, Vector3.UnitY);

        var world = new Vector3(12f, -8f, 20f);
        var screen = MathFunctions.Project(world, viewport, proj, view);
        var unprojected = MathFunctions.Unproject(screen, viewport, proj, view);

        Assert.Equal(world.X, unprojected.X, precision: 2);
        Assert.Equal(world.Y, unprojected.Y, precision: 2);
        Assert.Equal(world.Z, unprojected.Z, precision: 2);
    }

    [Fact]
    public void Project_PointBehindCamera_ReturnsSentinel()
    {
        var viewport = new[] { 0, 0, 800, 600 };
        var proj = Matrix4x4.CreatePerspectiveFieldOfView((float)(Math.PI / 2), 800f / 600f, 1f, 1000f);
        var view = Matrix4x4.CreateLookAt(new Vector3(0, 0, 100), Vector3.Zero, Vector3.UnitY);

        var behind = MathFunctions.Project(new Vector3(0, 0, 200), viewport, proj, view);
        Assert.Equal(new Vector3(1000000, 1000000, 1000000), behind);
    }

    [Fact]
    public void Unproject_SingularMatrix_Throws()
    {
        var viewport = new[] { 0, 0, 800, 600 };
        Assert.Throws<Exception>(() =>
            MathFunctions.Unproject(Vector3.Zero, viewport, new Matrix4x4(), Matrix4x4.Identity));
    }
}
