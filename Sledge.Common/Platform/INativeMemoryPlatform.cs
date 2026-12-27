using System;

namespace Sledge.Common.Platform
{
    /// <summary>
    /// Abstracts native unmanaged memory copy operations.
    /// </summary>
    public interface INativeMemoryPlatform
    {
        /// <summary>
        /// Copies <paramref name="size"/> bytes from <paramref name="source"/> to <paramref name="destination"/>.
        /// </summary>
        void CopyMemory(IntPtr destination, IntPtr source, uint size);
    }
}
