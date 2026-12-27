using System.Collections.Generic;
using Sledge.Common.Shell.Documents;

namespace Sledge.Common.Platform
{
    /// <summary>
    /// Abstracts OS-specific file extension registration and association queries.
    /// </summary>
    public interface IFileAssociationPlatform
    {
        /// <summary>
        /// Registers handler metadata for the given document file extensions with the operating system.
        /// </summary>
        void RegisterExtensions(string programId, string programVersion, string executablePath, IEnumerable<FileExtensionInfo> extensions);

        /// <summary>
        /// Associates the specified file extensions with the application.
        /// </summary>
        void AssociateExtensions(string programId, string programVersion, IEnumerable<string> extensions);

        /// <summary>
        /// Returns the subset of <paramref name="candidateExtensions"/> currently associated with this application.
        /// </summary>
        IEnumerable<string> GetRegisteredExtensions(string programId, string programVersion, IEnumerable<string> candidateExtensions);
    }
}
