using System;

namespace Sledge.Shell.Update
{
	public enum UpdateCheckStatus
	{
		UpdateAvailable,
		UpToDate,
		ApiUnavailable,
		Error
	}

	public class UpdateCheckResult
	{
		public UpdateCheckStatus Status { get; }
		public UpdateReleaseDetails Release { get; }
		public BuildInfo BuildInfo { get; }
		public string ErrorMessage { get; }
		public Exception Exception { get; }

		private UpdateCheckResult(
			UpdateCheckStatus status,
			UpdateReleaseDetails release = null,
			BuildInfo buildInfo = null,
			string errorMessage = null,
			Exception exception = null)
		{
			Status = status;
			Release = release;
			BuildInfo = buildInfo;
			ErrorMessage = errorMessage;
			Exception = exception;
		}

		public static UpdateCheckResult Available(UpdateReleaseDetails release, BuildInfo buildInfo)
			=> new UpdateCheckResult(UpdateCheckStatus.UpdateAvailable, release: release, buildInfo: buildInfo);

		public static UpdateCheckResult UpToDate(UpdateReleaseDetails release, BuildInfo buildInfo)
			=> new UpdateCheckResult(UpdateCheckStatus.UpToDate, release: release, buildInfo: buildInfo);

		public static UpdateCheckResult ApiUnavailable(string errorMessage, Exception exception = null)
			=> new UpdateCheckResult(UpdateCheckStatus.ApiUnavailable, errorMessage: errorMessage, exception: exception);

		public static UpdateCheckResult Error(string errorMessage = null, Exception exception = null)
			=> new UpdateCheckResult(UpdateCheckStatus.Error, errorMessage: errorMessage, exception: exception);
	}
}
