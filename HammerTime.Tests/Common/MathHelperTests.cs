using System.Numerics;
using Sledge.Common;

namespace HammerTime.Tests.Common;

public class MathHelperTests
{
    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(90.0, Math.PI / 2)]
    [InlineData(180.0, Math.PI)]
    [InlineData(-45.0, -Math.PI / 4)]
    public void DegreesToRadians_Double_ConvertsCorrectly(double degrees, double expected)
    {
        Assert.Equal(expected, MathHelper.DegreesToRadians(degrees), precision: 10);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(90f, (float)(Math.PI / 2))]
    [InlineData(180f, (float)Math.PI)]
    public void DegreesToRadians_Float_ConvertsCorrectly(float degrees, float expected)
    {
        Assert.Equal(expected, MathHelper.DegreesToRadians(degrees), precision: 5);
    }

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(Math.PI / 2, 90.0)]
    [InlineData(Math.PI, 180.0)]
    [InlineData(-Math.PI / 4, -45.0)]
    public void RadiansToDegrees_Double_ConvertsCorrectly(double radians, double expected)
    {
        Assert.Equal(expected, MathHelper.RadiansToDegrees(radians), precision: 10);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData((float)(Math.PI / 2), 90f)]
    [InlineData((float)Math.PI, 180f)]
    public void RadiansToDegrees_Float_ConvertsCorrectly(float radians, float expected)
    {
        Assert.Equal(expected, MathHelper.RadiansToDegrees(radians), precision: 5);
    }

    [Fact]
    public void ExtractEulerAngles_IdentityMatrix_ReturnsZeroVector()
    {
        var angles = MathHelper.ExtractEulerAngles(Matrix4x4.Identity);
        Assert.Equal(0f, angles.X, precision: 5);
        Assert.Equal(0f, angles.Y, precision: 5);
        Assert.Equal(0f, angles.Z, precision: 5);
    }

    [Fact]
    public void ExtractEulerAngles_GimbalLock_SetsXToZero()
    {
        var rotY90 = Matrix4x4.CreateRotationY(-(float)(Math.PI / 2));
        var angles = MathHelper.ExtractEulerAngles(rotY90);
        Assert.Equal(0f, angles.X, precision: 5);
        Assert.Equal((float)(Math.PI / 2), angles.Y, precision: 4);
    }
}
