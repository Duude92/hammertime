using Sledge.FileSystem;

namespace HammerTime.Tests.FileSystem;

public class VirtualFileTests
{
    [Fact]
    public void VirtualFile_LeafFile_HasExpectedMetadata()
    {
        var root = new VirtualFile(null, "root", Array.Empty<IFile>());
        var file = new VirtualFile(root, "textures.wad");

        Assert.Equal(FileSystemType.Virtual, file.Type);
        Assert.False(file.IsContainer);
        Assert.Equal("textures.wad", file.Name);
        Assert.Equal("textures", file.NameWithoutExtension);
        Assert.Equal("wad", file.Extension);
        Assert.True(file.Exists);
        Assert.Same(root, file.Parent);
    }

    [Fact]
    public void VirtualFile_Container_FiltersChildrenAndFiles()
    {
        var subDir = new VirtualFile(null, "maps", Array.Empty<IFile>());
        var wad1 = new VirtualFile(null, "halflife.wad");
        var wad2 = new VirtualFile(null, "liquids.wad");
        var bsp = new VirtualFile(null, "c1a0.bsp");

        var root = new VirtualFile(null, "valve", new IFile[] { subDir, wad1, wad2, bsp });

        Assert.True(root.IsContainer);
        Assert.Equal(1, root.NumChildren);
        Assert.Equal(3, root.NumFiles);
        Assert.Same(subDir, root.GetChild("maps"));
        Assert.Same(wad1, root.GetFile("HALFLIFE.WAD"));
        Assert.Equal(2, root.GetFilesWithExtension("wad").Count());
        Assert.Single(root.GetFiles("^liquid"));
        Assert.Single(root.GetChildren("^map"));
    }
}
