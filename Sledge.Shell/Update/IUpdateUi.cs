using System.Threading.Tasks;

namespace Sledge.Shell.Update
{
	public enum UpdateInstallPromptResult
	{
		Cancel,
		InstallNow,
		InstallOnExit
	}

	public interface IUpdateUi
	{
		string UiFlavor { get; }
		void ShowUpdateAvailable(UpdateReleaseDetails details);
		void ShowNoUpdates(string title, string message);
		void ShowUpdateError(string title, string message);
		Task<UpdateInstallPromptResult> PromptInstallUpdateAsync(string title, string message);
	}
}
