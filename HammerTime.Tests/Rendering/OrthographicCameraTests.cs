using System.Numerics;
using Sledge.Rendering.Cameras;

namespace HammerTime.Tests.Rendering;

public class OrthographicCameraTests
{
    [Fact]
    public void PositionAndZoom_ClampAndIgnoreInvalidValues()
    {
        var cam = new OrthographicCamera(OrthographicCamera.OrthographicType.Top)
        {
            Position = new Vector3(500000, -500000, 10)
        };
        Assert.Equal(new Vector3(131072, -131072, 10), cam.Position);

        cam.Zoom = 1000f;
        Assert.Equal(256f, cam.Zoom);

        cam.Zoom = 0f;
        Assert.Equal(0.001f, cam.Zoom);

        cam.Zoom = 2f;
        cam.Zoom = float.NaN;
        cam.Zoom = float.PositiveInfinity;
        Assert.Equal(2f, cam.Zoom);
    }

    [Theory]
    [InlineData(OrthographicCamera.OrthographicType.Top)]
    [InlineData(OrthographicCamera.OrthographicType.Front)]
    [InlineData(OrthographicCamera.OrthographicType.Side)]
    public void ScreenToWorld_And_WorldToScreen_RoundTrip(OrthographicCamera.OrthographicType viewType)
    {
        var cam = new OrthographicCamera(viewType)
        {
            Width = 800,
            Height = 600,
            Zoom = 2f,
            Position = new Vector3(10, -20, 0)
        };

        var screen = new Vector3(250, 150, 0);
        var world = cam.ScreenToWorld(screen);
        var back = cam.WorldToScreen(world);

        Assert.Equal(screen.X, back.X, precision: 3);
        Assert.Equal(screen.Y, back.Y, precision: 3);
    }

    [Fact]
    public void Serialise_And_InternalConstructor_RoundTrip()
    {
        var cam = new OrthographicCamera(OrthographicCamera.OrthographicType.Front)
        {
            Position = new Vector3(12.5f, -34.25f, 56f),
            Zoom = 4f
        };

        // Uses InternalsVisibleTo configured in Sledge.Rendering.csproj
        var serialised = cam.Serialise();
        var restored = new OrthographicCamera(serialised);

        Assert.Equal(cam.ViewType, restored.ViewType);
        Assert.Equal(cam.Position, restored.Position);
        Assert.Equal(cam.Zoom, restored.Zoom);
    }

    [Fact]
    public void UnitsAndPixels_ConvertUsingZoom()
    {
        var cam = new OrthographicCamera(OrthographicCamera.OrthographicType.Top) { Zoom = 2.5f };
        Assert.Equal(25f, cam.UnitsToPixels(10f), precision: 4);
        Assert.Equal(10f, cam.PixelsToUnits(25f), precision: 4);
    }
}
