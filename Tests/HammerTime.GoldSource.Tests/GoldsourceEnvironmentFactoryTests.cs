using System.ComponentModel.Composition.Hosting;
using Sledge.BspEditor.Environment;
using Sledge.BspEditor.Environment.Goldsource;
using Sledge.Common;

namespace HammerTime.GoldSource.Tests;

public class GoldsourceEnvironmentFactoryTests
{
    public GoldsourceEnvironmentFactoryTests()
    {
        Container.Initialise(new CompositionContainer());
    }

    [Fact]
    public void Factory_Metadata_IsExpected()
    {
        var factory = new GoldsourceEnvironmentFactory();
        Assert.Equal(typeof(GoldsourceEnvironment), factory.Type);
        Assert.Equal("GoldsourceEnvironment", factory.TypeName);
    }

    [Fact]
    public void Deserialise_And_Serialise_RoundTripCoreProperties()
    {
        var factory = new GoldsourceEnvironmentFactory();
        var serialised = new SerialisedEnvironment
        {
            ID = "hl1-test",
            Name = "Half-Life",
            Type = factory.TypeName
        };
        serialised.Properties["BaseDirectory"] = "/games/hl";
        serialised.Properties["GameDirectory"] = "valve";
        serialised.Properties["DefaultGridSize"] = "32";
        serialised.Properties["FgdFiles"] = "halflife.fgd;custom.fgd";

        var env = Assert.IsType<GoldsourceEnvironment>(factory.Deserialise(serialised));
        Assert.Equal("hl1-test", env.ID);
        Assert.Equal("Half-Life", env.Name);
        Assert.Equal("/games/hl", env.BaseDirectory);
        Assert.Equal("valve", env.GameDirectory);
        Assert.Equal(32f, env.DefaultGridSize);
        Assert.Equal(new[] { "halflife.fgd", "custom.fgd" }, env.FgdFiles);

        var roundTripped = factory.Serialise(env);
        Assert.Equal("hl1-test", roundTripped.ID);
        Assert.Equal("Half-Life", roundTripped.Name);
        Assert.Equal("/games/hl", roundTripped.Properties["BaseDirectory"]);
        Assert.Equal("valve", roundTripped.Properties["GameDirectory"]);
    }
}
