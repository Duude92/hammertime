using System.Numerics;
using Sledge.Rendering.Cameras;

namespace HammerTime.Tests.Rendering;

public class PerspectiveCameraTests
{
    [Fact]
    public void PositionAndAngles_IgnoreNaNAndInfinityComponents()
    {
        var cam = new PerspectiveCamera
        {
            Position = new Vector3(10, 20, 30),
            Angles = new Vector3(0.5f, 1.0f, 0.25f)
        };

        cam.Position = new Vector3(float.NaN, 50, float.PositiveInfinity);
        Assert.Equal(new Vector3(10, 50, 30), cam.Position);

        cam.Angles = new Vector3(float.NegativeInfinity, 1.2f, float.NaN);
        Assert.Equal(new Vector3(0.5f, 1.2f, 0.25f), cam.Angles);
    }

    [Fact]
    public void Tilt_ClampsWithinVerticalBounds()
    {
        var cam = new PerspectiveCamera();
        cam.Tilt(1000f);
        Assert.Equal(0.01f, cam.Angles.Y, precision: 5);

        cam.Tilt(-1000f);
        Assert.Equal((float)Math.PI - 0.01f, cam.Angles.Y, precision: 4);
    }

    [Fact]
    public void AdvanceAndAscendAbsolute_MovePosition()
    {
        var cam = new PerspectiveCamera
        {
            Position = Vector3.Zero
        };

        var before = cam.Position;
        cam.AscendAbsolute(10f);
        Assert.Equal(new Vector3(0, 0, 10), cam.Position);

        cam.Advance(10f);
        Assert.NotEqual(before, cam.Position);
    }

    [Fact]
    public void Serialise_And_InternalConstructor_RoundTrip()
    {
        var cam = new PerspectiveCamera
        {
            Position = new Vector3(10, -20, 30),
            Angles = new Vector3(0.5f, 1.2f, 0.1f),
            FOV = 75,
            ClipDistance = 4096
        };

        // Uses InternalsVisibleTo configured in Sledge.Rendering.csproj
        var serialised = cam.Serialise();
        var restored = new PerspectiveCamera(serialised);

        Assert.Equal(cam.Position, restored.Position);
        Assert.Equal(cam.Angles, restored.Angles);
        Assert.Equal(cam.FOV, restored.FOV);
        Assert.Equal(cam.ClipDistance, restored.ClipDistance);
    }
}
