using System.Drawing;
using System.Numerics;
using Sledge.BspEditor.Primitives;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.BspEditor.Rendering.ChangeHandlers;

namespace Sledge.BspEditor.Rendering.Tests;

public class EntitySpriteTests
{
    [Fact]
    public void Constructor_And_GetBoundingBox_ComputeScaledBoundsAtEntityOrigin()
    {
        var sprite = new EntitySprite("sprites/glow01.spr", 2f, Color.White, new SizeF(16, 32), 10, null);
        var entity = new Entity(1) { Origin = new Vector3(10, 20, 30) };

        Assert.Equal("sprites/glow01.spr", sprite.Name);
        Assert.Equal(2f, sprite.Scale);
        Assert.Equal(10, sprite.Framerate);
        Assert.False(sprite.ContentsReplaced);

        var box = sprite.GetBoundingBox(entity);
        Assert.NotNull(box);
        Assert.Equal(new Vector3(-6, 4, -2), box!.Start);
        Assert.Equal(new Vector3(26, 36, 62), box.End);
    }

    [Fact]
    public void GetBoundingBox_EmptyNameOrSize_ReturnsNull()
    {
        var sprite = new EntitySprite("", 1f, Color.White, SizeF.Empty, 1, null);
        var entity = new Entity(2);
        Assert.Null(sprite.GetBoundingBox(entity));
    }

    [Fact]
    public void ToSerialisedObject_RoundTripsThroughConstructor()
    {
        var original = new EntitySprite("sprites/light.spr", 1.5f, Color.FromArgb(255, 100, 150, 200), new SizeF(8, 12), 5, null);
        var so = original.ToSerialisedObject();
        var restored = new EntitySprite(so);

        Assert.Equal("sprites/light.spr", restored.Name);
        Assert.Equal(1.5f, restored.Scale);
        Assert.Equal(new SizeF(8, 12), restored.Size);
    }
}
