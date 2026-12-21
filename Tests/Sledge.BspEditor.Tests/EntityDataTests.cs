using System.Numerics;
using Sledge.BspEditor.Primitives.MapObjectData;

namespace HammerTime.Tests.BspEditor;

public class EntityDataTests
{
    [Fact]
    public void SetGetUnset_TypedProperties_WorkCorrectly()
    {
        var data = new EntityData();
        data.Set("health", 100);
        data.Set("scale", 1.5f);
        data.Set("targetname", "door_1");

        Assert.Equal(100, data.Get<int>("health"));
        Assert.Equal(1.5f, data.Get<float>("scale"));
        Assert.Equal("door_1", data.GetStringProperty("targetname", ""));
        Assert.Equal(42, data.Get("missing", 42));

        data.Unset("health");
        Assert.Equal(0, data.Get<int>("health"));
    }

    [Fact]
    public void GetVector3_ValidAndInvalidValues_ReturnsExpected()
    {
        var data = new EntityData();
        data.Properties["origin"] = "16 -32.5 64";
        data.Properties["bad"] = "16 -32";
        data.Properties["nonnumeric"] = "a b c";

        Assert.Equal(new Vector3(16f, -32.5f, 64f), data.GetVector3("origin"));
        Assert.Null(data.GetVector3("bad"));
        Assert.Null(data.GetVector3("nonnumeric"));
        Assert.Null(data.GetVector3("absent"));
    }

    [Fact]
    public void ToSerialisedObject_RoundTripsThroughConstructor()
    {
        var original = new EntityData
        {
            Name = "info_player_start",
            Flags = 4
        };
        original.Set("origin", "0 0 32");

        var serialised = original.ToSerialisedObject();
        var restored = new EntityData(serialised);

        Assert.Equal("info_player_start", restored.Name);
        Assert.Equal(4, restored.Flags);
        Assert.Equal("0 0 32", restored.GetStringProperty("origin", ""));
    }

    [Fact]
    public void Clone_CreatesIndependentCopy()
    {
        var original = new EntityData { Name = "light", Flags = 1 };
        original.Set("_light", "255 255 255 200");

        var clone = Assert.IsType<EntityData>(original.Clone());
        clone.Name = "light_spot";
        clone.Set("_light", "0 0 0 0");

        Assert.Equal("light", original.Name);
        Assert.Equal("255 255 255 200", original.GetStringProperty("_light", ""));
    }
}
