using System.Numerics;
using Sledge.BspEditor.Grid;

namespace Sledge.BspEditor.Tests;

public class NoGridTests
{
    [Fact]
    public void NoGrid_HasConstantSpacingAndNoLines()
    {
        var grid = new NoGrid();

        Assert.Equal(1, grid.Spacing);
        grid.Spacing = 64;
        Assert.Equal(1, grid.Spacing);
        Assert.Equal("\u2013", grid.Description);

        Assert.Equal(new Vector3(3, -4, 5), grid.Snap(new Vector3(3.2f, -3.8f, 4.9f)));
        Assert.Equal(new Vector3(4, 5, 6), grid.AddStep(new Vector3(1, 2, 3), new Vector3(3, 3, 3)));
        Assert.Empty(grid.GetLines(Vector3.UnitZ, 1f, Vector3.Zero, new Vector3(64, 64, 64)));
    }
}
