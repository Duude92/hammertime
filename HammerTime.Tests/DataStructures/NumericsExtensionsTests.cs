using System.Drawing;
using System.Globalization;
using System.Numerics;
using Sledge.DataStructures.Geometric;

namespace HammerTime.Tests.DataStructures;

public class NumericsExtensionsTests
{
    [Fact]
    public void Normalise_ZeroVector_ReturnsZeroVector()
    {
        Assert.Equal(Vector3.Zero, Vector3.Zero.Normalise());
    }

    [Fact]
    public void Normalise_NonZeroVector_ReturnsUnitLength()
    {
        var norm = new Vector3(3, 4, 0).Normalise();
        Assert.Equal(1f, norm.Length(), precision: 5);
        Assert.True(norm.EquivalentTo(new Vector3(0.6f, 0.8f, 0)));
    }

    [Fact]
    public void Snap_RoundsEachComponentToGridStep()
    {
        var snapped = new Vector3(13, -7, 32).Snap(8f);
        Assert.Equal(new Vector3(16, -8, 32), snapped);
    }

    [Fact]
    public void Parse_InvariantCulture_ParsesCorrectly()
    {
        var vec = NumericsExtensions.Parse("1.5", "-2.25", "3.0", NumberStyles.Float, CultureInfo.InvariantCulture);
        Assert.Equal(new Vector3(1.5f, -2.25f, 3.0f), vec);
    }

    [Fact]
    public void ClosestAxis_TieBreakOrderIsXThenYThenZ()
    {
        Assert.Equal(Vector3.UnitX, new Vector3(1, 1, 1).ClosestAxis());
        Assert.Equal(Vector3.UnitY, new Vector3(0, 1, 1).ClosestAxis());
        Assert.Equal(Vector3.UnitZ, new Vector3(0, 0, -5).ClosestAxis());
    }

    [Fact]
    public void ColorAndVectorConversions_RoundTrip()
    {
        var color = Color.FromArgb(255, 64, 128, 255);
        var vec4 = color.ToVector4();
        var roundTripped = vec4.ToColor();

        Assert.Equal(color.A, roundTripped.A);
        Assert.Equal(color.R, roundTripped.R);
        Assert.Equal(color.G, roundTripped.G);
        Assert.Equal(color.B, roundTripped.B);
    }

    [Fact]
    public void Vector2AndVector3Conversions_WorkCorrectly()
    {
        var v2 = new Vector2(3, 4);
        var v3 = v2.ToVector3();
        Assert.Equal(new Vector3(3, 4, 0), v3);
        Assert.Equal(v2, v3.ToVector2());
    }
}
