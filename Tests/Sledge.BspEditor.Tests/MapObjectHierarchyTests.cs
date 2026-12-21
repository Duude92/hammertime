using System.Numerics;
using Sledge.BspEditor.Primitives;
using Sledge.BspEditor.Primitives.MapData;
using Sledge.BspEditor.Primitives.MapObjects;
using Sledge.DataStructures.Geometric;

namespace Sledge.BspEditor.Tests;

public class MapObjectHierarchyTests
{
    [Fact]
    public void RootGroupEntity_HierarchyLinksParentAndChildren()
    {
        var ung = new UniqueNumberGenerator();
        var root = new Root(ung.Next("MapObject"));
        var group = new Group(ung.Next("MapObject"));
        var entity = new Entity(ung.Next("MapObject"));

        group.Hierarchy.Parent = root;
        entity.Hierarchy.Parent = group;

        Assert.True(root.Hierarchy.HasChildren);
        Assert.Single(root.Hierarchy);
        Assert.Same(root, group.Hierarchy.Parent);
        Assert.Same(group, entity.Hierarchy.Parent);
        Assert.Single(group.Hierarchy);

        entity.Hierarchy.Parent = null;
        Assert.False(group.Hierarchy.HasChildren);
        Assert.Null(entity.Hierarchy.Parent);
    }

    [Fact]
    public void CordonBounds_DefaultAndClone_WorkCorrectly()
    {
        var bounds = new CordonBounds
        {
            Box = new Box(new Vector3(-128, -128, -128), new Vector3(128, 128, 128)),
            Enabled = true
        };

        var clone = Assert.IsType<CordonBounds>(bounds.Clone());
        Assert.True(clone.Enabled);
        Assert.Equal(bounds.Box.Start, clone.Box.Start);
        Assert.Equal(bounds.Box.End, clone.Box.End);
        Assert.True(bounds.AffectsRendering);
    }
}
