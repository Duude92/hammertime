namespace Sledge.Shell.Update
{
	public class UpdateDownloadProgress
	{
		public long BytesReceived { get; }
		public long? TotalBytesToReceive { get; }
		public int ProgressPercentage { get; }

		public UpdateDownloadProgress(long bytesReceived, long? totalBytesToReceive, int progressPercentage)
		{
			BytesReceived = bytesReceived;
			TotalBytesToReceive = totalBytesToReceive;
			ProgressPercentage = progressPercentage;
		}
	}
}
