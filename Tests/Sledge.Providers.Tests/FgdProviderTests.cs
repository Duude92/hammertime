using Sledge.DataStructures.GameData;
using Sledge.Providers;
using Sledge.Providers.GameData;

namespace Sledge.Providers.Tests;

public class FgdProviderTests : IDisposable
{
    private readonly string _tempDir;

    public FgdProviderTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "hammertime_fgd_tests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    private string WriteFgd(string name, string content)
    {
        var path = Path.Combine(_tempDir, name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public void OpenFile_MissingFile_ThrowsProviderException()
    {
        var provider = new FgdProvider();
        Assert.Throws<ProviderException>(() => provider.OpenFile(Path.Combine(_tempDir, "missing.fgd")));
    }

    [Fact]
    public void OpenFile_ParsesMapSizeClassesPropertiesChoicesFlagsAndIO()
    {
        var fgd = WriteFgd("test.fgd", @"
            // Comment line
            @mapsize(-4096, 4096)

            @MaterialExclusion
            [
                ""dev""
                ""tools""
            ]

            @BaseClass = Targetname
            [
                targetname(target_source) : ""Name"" : """" : ""Entity name""
            ]

            @PointClass base(Targetname) size(-16 -16 -36, 16 16 36) color(0 255 0) = info_player_start : ""Player Start""
            [
                style(choices) : ""Style"" : 0 =
                [
                    0 : ""Normal""
                    1 : ""Special""
                ]
                spawnflags(flags) =
                [
                    1 : ""Start Disabled"" : 0
                    2 : ""Silent"" : 1
                ]
                input Enable(void) : ""Enables the entity""
                output OnSpawn(void) : ""Fires on spawn""
            ]

            @SolidClass = func_wall : ""Solid Wall""
            [
                renderamt(integer) : ""FX Amount"" : 255
            ]
            ");

        var gd = new FgdProvider().OpenFile(fgd);

        Assert.Equal(-4096, gd.MapSizeLow);
        Assert.Equal(4096, gd.MapSizeHigh);
        Assert.Contains("dev", gd.MaterialExclusions);
        Assert.Contains("tools", gd.MaterialExclusions);

        var start = gd.Classes.Single(c => c.Name == "info_player_start");
        Assert.Equal(ClassType.Point, start.ClassType);
        Assert.Equal("Player Start", start.Description);
        Assert.Contains("Targetname", start.BaseClasses);
        Assert.Contains(start.Properties, p => p.Name == "style" && p.VariableType == VariableType.Choices && p.Options.Count == 2);
        Assert.Contains(start.Properties, p => p.Name == "spawnflags" && p.VariableType == VariableType.Flags && p.Options.Count == 2);
        Assert.Contains(start.InOuts, io => io.IOType == IOType.Input && io.Name == "Enable");
        Assert.Contains(start.InOuts, io => io.IOType == IOType.Output && io.Name == "OnSpawn");

        var wall = gd.Classes.Single(c => c.Name == "func_wall");
        Assert.Equal(ClassType.Solid, wall.ClassType);
        Assert.Contains(wall.Properties, p => p.Name == "renderamt" && p.DefaultValue == "255");
    }

    [Fact]
    public void OpenFile_WithInclude_MergesIncludedFgd()
    {
        WriteFgd("base.fgd", @"
            @BaseClass = BaseEntity
            [
                origin(string) : ""Origin""
            ]
            ");

        var main = WriteFgd("main.fgd", @"
            @include ""base.fgd""

            @PointClass base(BaseEntity) = light : ""Light""
            [
                _light(color255) : ""Brightness"" : ""255 255 255 200""
            ]
            ");

        var gd = new FgdProvider().OpenFile(main);

        Assert.Contains("base.fgd", gd.Includes);
        Assert.Contains(gd.Classes, c => c.Name == "BaseEntity");
        Assert.Contains(gd.Classes, c => c.Name == "light");
    }
}
