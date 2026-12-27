using System;

namespace Sledge.Common.Platform
{
    /// <summary>
    /// Cross-platform managed implementation of <see cref="INativeMemoryPlatform"/> using <see cref="Buffer.MemoryCopy"/>.
    /// </summary>
    public sealed class ManagedNativeMemoryPlatform : INativeMemoryPlatform
    {
        public unsafe void CopyMemory(IntPtr destination, IntPtr source, uint size)
        {
            if (size == 0) return;
            Buffer.MemoryCopy(source.ToPointer(), destination.ToPointer(), size, size);
        }
    }
}
