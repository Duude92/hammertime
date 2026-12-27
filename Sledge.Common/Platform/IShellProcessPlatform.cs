using System.Collections.Generic;

namespace Sledge.Common.Platform
{
    /// <summary>
    /// Abstracts OS-specific shell command invocation, deferred post-exit file operations, and URL launching.
    /// </summary>
    public interface IShellProcessPlatform
    {
        /// <summary>
        /// Builds the OS shell executable and argument string needed to execute <paramref name="command"/>.
        /// </summary>
        (string FileName, string Arguments) BuildShellCommand(string command);

        /// <summary>
        /// Spawns a detached OS shell command that copies all files from <paramref name="sourceDirectory"/>
        /// into <paramref name="destinationDirectory"/> after the current process exits.
        /// </summary>
        void SchedulePostExitFileCopy(string sourceDirectory, string destinationDirectory);

        /// <summary>
        /// Spawns a detached OS shell command that waits <paramref name="delaySeconds"/> seconds
        /// and deletes the specified files after the current process exits.
        /// </summary>
        void SchedulePostExitFileDelete(IEnumerable<string> filePaths, int delaySeconds = 2);

        /// <summary>
        /// Opens a URL using the operating system's default browser/handler.
        /// </summary>
        void OpenUrl(string url);
    }
}
