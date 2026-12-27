namespace Sledge.Common.Platform
{
    /// <summary>
    /// Aggregates operating-system-specific services so application and UI code
    /// remains decoupled from native system calls.
    /// </summary>
    public interface IPlatformServices
    {
        INativeWindowPlatform Window { get; }
        IFileAssociationPlatform FileAssociations { get; }
        INativeMemoryPlatform Memory { get; }
        IShellProcessPlatform Shell { get; }
    }
}
