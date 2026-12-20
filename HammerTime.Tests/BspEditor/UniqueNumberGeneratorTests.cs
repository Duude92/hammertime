using Sledge.BspEditor.Primitives;

namespace HammerTime.Tests.BspEditor;

public class UniqueNumberGeneratorTests
{
    [Fact]
    public void Next_IncrementsIndependentlyPerType()
    {
        var gen = new UniqueNumberGenerator();

        Assert.Equal(1, gen.Next("Solid"));
        Assert.Equal(2, gen.Next("Solid"));
        Assert.Equal(1, gen.Next("Entity"));
        Assert.Equal(3, gen.Next("Solid"));
    }

    [Fact]
    public void Seed_OnlyAdvancesForward()
    {
        var gen = new UniqueNumberGenerator();

        gen.Seed("Face", 10);
        Assert.Equal(11, gen.Next("Face"));

        gen.Seed("Face", 5);
        Assert.Equal(12, gen.Next("Face"));

        gen.Seed("Face", -3);
        Assert.Equal(13, gen.Next("Face"));
    }

    [Fact]
    public void Reset_SingleTypeAndAll_ResetsCounters()
    {
        var gen = new UniqueNumberGenerator();
        gen.Next("A");
        gen.Next("B");

        gen.Reset("A");
        Assert.Equal(1, gen.Next("A"));
        Assert.Equal(2, gen.Next("B"));

        gen.Reset();
        Assert.Equal(1, gen.Next("A"));
        Assert.Equal(1, gen.Next("B"));
    }
}
