using System.Numerics;
using Sledge.BspEditor.Grid;

namespace HammerTime.Tests.BspEditor;

public class SquareGridTests
{
    [Fact]
    public void Spacing_ClampsAndUpdatesStepAsPowerOfTwo()
    {
        var grid = new SquareGrid(512, -512, 16);
        Assert.Equal(4, grid.Spacing);

        grid.Spacing = 20;
        Assert.Equal(1024f, grid.Step);

        grid.Spacing = -10;
        Assert.Equal(0.25f, grid.Step);
    }

    [Fact]
    public void Snap_And_AddStep_UseGridStep()
    {
        var grid = new SquareGrid(512, -512, 16);

        Assert.Equal(new Vector3(16, -32, 0), grid.Snap(new Vector3(10, -25, 7)));
        Assert.Equal(new Vector3(16, -16, 32), grid.AddStep(Vector3.Zero, new Vector3(1, -1, 2)));
    }

    [Fact]
    public void GetLines_ValidNormals_ReturnsLinesWithinBounds()
    {
        var grid = new SquareGrid(64, -64, 32);

        var linesZ = grid.GetLines(Vector3.UnitZ, 1f, new Vector3(-64, -64, 0), new Vector3(64, 64, 0)).ToList();
        Assert.NotEmpty(linesZ);
        Assert.Contains(linesZ, l => l.Type == GridLineType.Axis);
        Assert.Contains(linesZ, l => l.Type == GridLineType.Boundary);
    }

    [Fact]
    public void GetLines_InvalidNormal_ThrowsArgumentOutOfRangeException()
    {
        var grid = new SquareGrid(64, -64, 32);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            grid.GetLines(new Vector3(1, 1, 0), 1f, new Vector3(-64, -64, 0), new Vector3(64, 64, 0)).ToList());
    }
}
