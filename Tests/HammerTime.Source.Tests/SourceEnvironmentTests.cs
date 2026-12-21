using System.ComponentModel.Composition.Hosting;
using HammerTime.Source.BspEditor.Environment.Source;
using HammerTime.Source.Primitives.MapObjectData;
using Sledge.BspEditor.Environment;
using Sledge.Common;

namespace HammerTime.Source.Tests;

public class SourceEnvironmentTests
{
    public SourceEnvironmentTests()
    {
        Container.Initialise(new CompositionContainer());
    }

    [Fact]
    public void SourceEnvironmentFactory_Deserialise_And_Serialise_RoundTrip()
    {
        var factory = new SourceEnvironmentFactory();
        Assert.Equal(typeof(SourceEnvironment), factory.Type);
        Assert.Equal("SourceEnvironment", factory.TypeName);

        var serialised = new SerialisedEnvironment
        {
            ID = "hl2-test",
            Name = "Half-Life 2",
            Type = factory.TypeName
        };
        serialised.Properties["BaseDirectory"] = "/games/hl2";
        serialised.Properties["GameDirectory"] = "hl2";

        var env = Assert.IsType<SourceEnvironment>(factory.Deserialise(serialised));
        Assert.Equal("hl2-test", env.ID);
        Assert.Equal("Half-Life 2", env.Name);
        Assert.Equal("/games/hl2", env.BaseDirectory);
        Assert.Equal("hl2", env.GameDirectory);

        var roundTripped = factory.Serialise(env);
        Assert.Equal("hl2-test", roundTripped.ID);
        Assert.Equal("/games/hl2", roundTripped.Properties["BaseDirectory"]);
    }

    [Fact]
    public void Displacement_Constructor_InitializesIdTextureAndVertices()
    {
        var disp = new Displacement(42);
        Assert.Equal(42, disp.ID);
        Assert.NotNull(disp.Texture);
        Assert.NotNull(disp.Vertices);
    }
}
