using Sledge.Packages;
using Sledge.Packages.Pak;

namespace Sledge.Packages.Tests;

public class PakEntryTests
{
    [Fact]
    public void PakEntry_NestedPath_ExtractsNameAndParentPath()
    {
        var entry = new PakEntry(null!, "maps/c1a0/world.bsp", 128, 4096);

        Assert.Equal("world.bsp", entry.Name);
        Assert.Equal("maps/c1a0/world.bsp", entry.FullName);
        Assert.Equal("maps/c1a0", entry.ParentPath);
        Assert.Equal(128, entry.Offset);
        Assert.Equal(4096, entry.Length);
    }

    [Fact]
    public void PakEntry_RootPath_HasEmptyParentPath()
    {
        var entry = new PakEntry(null!, "config.cfg", 0, 64);

        Assert.Equal("config.cfg", entry.Name);
        Assert.Equal("", entry.ParentPath);
    }

    [Fact]
    public void PackageException_Constructors_PreserveMessageAndInner()
    {
        var empty = new PackageException();
        Assert.NotNull(empty);

        var withMsg = new PackageException("bad archive");
        Assert.Equal("bad archive", withMsg.Message);

        var inner = new IOException("eof");
        var withInner = new PackageException("read failed", inner);
        Assert.Equal("read failed", withInner.Message);
        Assert.Same(inner, withInner.InnerException);
    }
}
