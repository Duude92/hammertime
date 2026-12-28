using System;
using System.ComponentModel.Composition;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace Sledge.Shell.Update
{
	public interface IUpdateService
	{
		string ReleaseNotesUrl { get; }
		BuildInfo GetBuildInfo(string buildFilePath = "./build");
		Task<UpdateReleaseDetails> GetLatestReleaseDetailsAsync(string architecture, CancellationToken cancellationToken = default, string uiFlavor = null);
		Task<UpdateReleaseDetails> GetLatestReleaseDetailsAsync(string tag, string architecture, CancellationToken cancellationToken = default, string uiFlavor = null);
		Task<UpdateCheckResult> CheckForUpdatesAsync(string architecture, CancellationToken cancellationToken = default, string uiFlavor = null);
		string GetDownloadFilePath(UpdateReleaseDetails details);
		Task<string> DownloadUpdateAsync(
			UpdateReleaseDetails details,
			string destinationFile,
			IProgress<UpdateDownloadProgress> progress = null,
			CancellationToken cancellationToken = default);
		void LaunchInstaller(string installerFilePath, string installDirectory = null);
	}

	[Export(typeof(IUpdateService))]
	public class UpdateService : IUpdateService
	{
		public const string GithubReleasesApiUrl = "https://api.github.com/repos/Duude92/hammertime/releases?page=1";
		public const string DefaultReleaseNotesUrl = "https://github.com/Duude92/hammertime/pull/1";
		private const string UserAgent = "Duude92/hammertime";

		private static readonly HttpClient HttpClient = CreateHttpClient();

		public string ReleaseNotesUrl => DefaultReleaseNotesUrl;

		private static HttpClient CreateHttpClient()
		{
			ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
			var client = new HttpClient();
			client.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
			return client;
		}

		public BuildInfo GetBuildInfo(string buildFilePath = "./build")
		{
			if (!File.Exists(buildFilePath))
			{
				return new BuildInfo { BuildTime = new DateTime(), Tag = "latest" };
			}

			using (TextReader reader = new StreamReader(buildFilePath))
			{
				var buildTimeLine = reader.ReadLine();
				var tagLine = reader.ReadLine();

				var buildTime = DateTime.TryParseExact(
					buildTimeLine,
					"yyyy-MM-dd HH:mm",
					CultureInfo.InvariantCulture,
					DateTimeStyles.None,
					out var parsedTime)
					? parsedTime
					: new DateTime();

				return new BuildInfo
				{
					BuildTime = buildTime,
					Tag = string.IsNullOrWhiteSpace(tagLine) ? "latest" : tagLine
				};
			}
		}

		private static string ResolveUiFlavor(string uiFlavor)
		{
			if (!string.IsNullOrWhiteSpace(uiFlavor)) return uiFlavor;

			return AppDomain.CurrentDomain.GetAssemblies()
				.Any(a => string.Equals(a.GetName().Name, "HammerTime.UI.Av", StringComparison.OrdinalIgnoreCase))
				? "avalonia"
				: "winforms";
		}

		public Task<UpdateReleaseDetails> GetLatestReleaseDetailsAsync(string architecture, CancellationToken cancellationToken = default, string uiFlavor = null)
		{
			var buildInfo = GetBuildInfo();
			return GetLatestReleaseDetailsAsync(buildInfo.Tag, architecture, cancellationToken, uiFlavor);
		}

		public async Task<UpdateReleaseDetails> GetLatestReleaseDetailsAsync(string tag, string architecture, CancellationToken cancellationToken = default, string uiFlavor = null)
		{
			using (var request = new HttpRequestMessage(HttpMethod.Get, GithubReleasesApiUrl))
			using (var response = await HttpClient.SendAsync(request, cancellationToken).ConfigureAwait(false))
			{
				response.EnsureSuccessStatusCode();
				var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
				return new UpdateReleaseDetails(json, tag, architecture, ResolveUiFlavor(uiFlavor));
			}
		}

		public async Task<UpdateCheckResult> CheckForUpdatesAsync(string architecture, CancellationToken cancellationToken = default, string uiFlavor = null)
		{
			var buildInfo = GetBuildInfo();

			UpdateReleaseDetails details;
			try
			{
				details = await GetLatestReleaseDetailsAsync(buildInfo.Tag, architecture, cancellationToken, uiFlavor).ConfigureAwait(false);
			}
			catch (HttpRequestException ex)
			{
				return UpdateCheckResult.ApiUnavailable(
					"Github WebApi is unavailable.\nYou can try to check for updates later, or download manually from GitHub.",
					ex);
			}
			catch (Exception ex) when (!(ex is OperationCanceledException))
			{
				return UpdateCheckResult.Error(ex.Message, ex);
			}

			if (details == null || !details.Exists)
			{
				return UpdateCheckResult.Error();
			}

			if (details.PublishDate < buildInfo.BuildTime.AddMinutes(15))
			{
				return UpdateCheckResult.UpToDate(details, buildInfo);
			}

			return UpdateCheckResult.Available(details, buildInfo);
		}

		public string GetDownloadFilePath(UpdateReleaseDetails details)
		{
			if (details == null) throw new ArgumentNullException(nameof(details));
			return Path.Combine(Path.GetTempPath(), details.FileName);
		}

		public async Task<string> DownloadUpdateAsync(
			UpdateReleaseDetails details,
			string destinationFile,
			IProgress<UpdateDownloadProgress> progress = null,
			CancellationToken cancellationToken = default)
		{
			if (details == null) throw new ArgumentNullException(nameof(details));
			if (string.IsNullOrWhiteSpace(details.DownloadUrl)) throw new ArgumentException("Download URL is missing.", nameof(details));
			if (string.IsNullOrWhiteSpace(destinationFile)) throw new ArgumentException("Destination file path is required.", nameof(destinationFile));

			try
			{
				using (var request = new HttpRequestMessage(HttpMethod.Get, details.DownloadUrl))
				{
					request.Headers.Accept.Clear();
					request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/octet-stream"));

					using (var response = await HttpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false))
					{
						response.EnsureSuccessStatusCode();

						var totalBytes = response.Content.Headers.ContentLength;
						using (var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false))
						using (var fileStream = new FileStream(destinationFile, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true))
						{
							var buffer = new byte[81920];
							long totalRead = 0;
							int lastReportedPercentage = -1;
							int bytesRead;

							while ((bytesRead = await contentStream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false)) > 0)
							{
								await fileStream.WriteAsync(buffer, 0, bytesRead, cancellationToken).ConfigureAwait(false);
								totalRead += bytesRead;

								var percentage = totalBytes.HasValue && totalBytes.Value > 0
									? (int)Math.Clamp(totalRead * 100L / totalBytes.Value, 0L, 100L)
									: 0;

								if (percentage != lastReportedPercentage || !totalBytes.HasValue)
								{
									lastReportedPercentage = percentage;
									progress?.Report(new UpdateDownloadProgress(totalRead, totalBytes, percentage));
								}
							}
						}
					}
				}

				return destinationFile;
			}
			catch
			{
				try
				{
					if (File.Exists(destinationFile)) File.Delete(destinationFile);
				}
				catch
				{
					// Ignore cleanup errors on failed/cancelled download
				}

				throw;
			}
		}

		public void LaunchInstaller(string installerFilePath, string installDirectory = null)
		{
			if (string.IsNullOrWhiteSpace(installerFilePath) || !File.Exists(installerFilePath)) return;

			var loc = installDirectory
				?? Path.GetDirectoryName(Assembly.GetEntryAssembly()?.Location)
				?? AppContext.BaseDirectory?.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

			var arguments = "/S" + (!string.IsNullOrWhiteSpace(loc) ? " /D=" + loc : "");
#if DEBUG
			arguments = "";
#endif
			var startInfo = new ProcessStartInfo
			{
				FileName = installerFilePath,
				Arguments = arguments,
				Verb = "runas",
				UseShellExecute = true
			};
			Process.Start(startInfo);
		}
	}
}
