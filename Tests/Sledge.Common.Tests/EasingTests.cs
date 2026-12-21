using Sledge.Common.Easings;

namespace HammerTime.Tests.Common;

public class EasingTests
{
    [Theory]
    [InlineData(EasingType.Linear)]
    [InlineData(EasingType.Quadratic)]
    [InlineData(EasingType.Cubic)]
    [InlineData(EasingType.Quartic)]
    [InlineData(EasingType.Quintic)]
    [InlineData(EasingType.Sinusoidal)]
    [InlineData(EasingType.Circular)]
    public void Evaluate_EndpointsForStandardEasings_ReturnZeroAndOne(EasingType type)
    {
        foreach (EasingDirection dir in Enum.GetValues<EasingDirection>())
        {
            var easing = Easing.FromType(type, dir);
            Assert.Equal(0.0, easing.Evaluate(0.0), precision: 8);
            Assert.Equal(1.0, easing.Evaluate(1.0), precision: 8);
        }
    }

    [Fact]
    public void Evaluate_Constant_ReturnsOneForInAndZeroForOut()
    {
        Assert.Equal(1.0, Easing.FromType(EasingType.Constant, EasingDirection.In).Evaluate(0.25));
        Assert.Equal(0.0, Easing.FromType(EasingType.Constant, EasingDirection.Out).Evaluate(0.25));
    }

    [Fact]
    public void Evaluate_Quadratic_InOut_IsSymmetricAroundHalf()
    {
        var easing = Easing.FromType(EasingType.Quadratic, EasingDirection.InOut);
        Assert.Equal(0.5, easing.Evaluate(0.5), precision: 8);
        Assert.Equal(1.0 - easing.Evaluate(0.25), easing.Evaluate(0.75), precision: 8);
    }

    [Fact]
    public void Evaluate_InvalidDirection_ThrowsArgumentOutOfRangeException()
    {
        var easing = new Easing(x => x, (EasingDirection)999);
        Assert.Throws<ArgumentOutOfRangeException>(() => easing.Evaluate(0.5));
    }
}
