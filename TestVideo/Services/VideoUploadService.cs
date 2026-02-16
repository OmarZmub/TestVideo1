using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text.Json;
using TestVideo.Helpers;
using TestVideo.Models;

namespace TestVideo.Services
{
    public class VideoUploadService : IVideoUploadService
	{
		private readonly HttpClient _httpClient;
		private readonly ILogger<VideoUploadService> _logger;
		private readonly string _apiBaseUrl;

		public VideoUploadService(
			HttpClient httpClient,
			ILogger<VideoUploadService> logger,
			IConfiguration configuration)
		{
			_httpClient = httpClient;
			_logger = logger;
			_apiBaseUrl = configuration["ApiSettings:BaseUrl"]
				?? throw new InvalidOperationException("API Base URL not configured");
		}

		public async Task<UploadSession> UploadVideoAsync(
			string videoFilePath,
			Guid sessionId,
			int chunkSizeInMB = 5,
			CancellationToken cancellationToken = default)
		{
			var session = new UploadSession
			{
				SessionId = sessionId,
				VideoFilePath = videoFilePath,
				StartTime = DateTime.UtcNow,
				ChunkSize = chunkSizeInMB * 1024 * 1024
			};

			try
			{
				// Validate file exists
				if (!File.Exists(videoFilePath))
				{
					throw new FileNotFoundException($"Video file not found: {videoFilePath}");
				}

				var fileInfo = new FileInfo(videoFilePath);
				session.TotalFileSize = fileInfo.Length;
				session.TotalChunks = (int)Math.Ceiling((double)session.TotalFileSize / session.ChunkSize);

				_logger.LogInformation(
					"Starting video upload - File: {FileName}, Size: {Size:N0} bytes, Chunks: {Chunks}",
					fileInfo.Name,
					session.TotalFileSize,
					session.TotalChunks);

				// Read and upload chunks
				using var fileStream = new FileStream(
					videoFilePath,
					FileMode.Open,
					FileAccess.Read,
					FileShare.Read,
					bufferSize: 81920,
					useAsync: true);

				for (int chunkNumber = 1; chunkNumber <= session.TotalChunks; chunkNumber++)
				{
					cancellationToken.ThrowIfCancellationRequested();

					var chunkData = await ReadChunkAsync(
						fileStream,
						session.ChunkSize,
						cancellationToken);

					var chunkHash = await FileHashHelper.ComputeSHA256Async(chunkData);

					_logger.LogInformation(
						"Uploading chunk {ChunkNumber}/{TotalChunks} - Size: {Size:N0} bytes, Hash: {Hash}",
						chunkNumber,
						session.TotalChunks,
						chunkData.Length,
						chunkHash.Substring(0, 8));

					var response = await UploadChunkAsync(
						sessionId,
						chunkNumber,
						session.TotalChunks,
						chunkData,
						chunkHash,
						session.TotalFileSize,
						cancellationToken);

					if (response != null)
					{
						session.UploadedChunks = response.UploadedChunks;

						_logger.LogInformation(
							"Chunk uploaded successfully - Progress: {Progress}%, Uploaded: {Uploaded}/{Total}",
							response.UploadProgress,
							response.UploadedChunks,
							response.TotalChunks);

						if (response.IsComplete)
						{
							_logger.LogInformation(
								"✅ Upload completed! Message: {Message}",
								response.Message);

							if (!string.IsNullOrEmpty(response.ProcessedVideoUrl))
							{
								_logger.LogInformation(
									"🎥 Processed Video URL: {Url}",
									response.ProcessedVideoUrl);
							}

							if (!string.IsNullOrEmpty(response.CloudflareVideoId))
							{
								_logger.LogInformation(
									"☁️ Cloudflare Video ID: {VideoId}",
									response.CloudflareVideoId);
							}

							session.IsCompleted = true;
						}
					}
					else
					{
						var errorMessage = $"Failed to upload chunk {chunkNumber}";
						_logger.LogError(errorMessage);
						session.Errors.Add(errorMessage);
						session.HasErrors = true;
						break;
					}

					// Small delay between chunks to simulate network conditions
					await Task.Delay(100, cancellationToken);
				}

				session.EndTime = DateTime.UtcNow;

				_logger.LogInformation(
					"Upload session finished - Duration: {Duration}, Speed: {Speed:F2} MB/s, Status: {Status}",
					session.GetElapsedTime(),
					session.GetUploadSpeed(),
					session.IsCompleted ? "Success" : "Failed");

				return session;
			}
			catch (Exception ex)
			{
				session.EndTime = DateTime.UtcNow;
				session.HasErrors = true;
				session.Errors.Add(ex.Message);

				_logger.LogError(ex, "Upload failed with exception");
				throw;
			}
		}

		public async Task<UploadVideoChunkResponse?> UploadChunkAsync(
			Guid sessionId,
			int chunkNumber,
			int totalChunks,
			byte[] chunkData,
			string chunkHash,
			long totalVideoSize,
			CancellationToken cancellationToken = default)
		{
			try
			{
				var endpoint = $"{_apiBaseUrl}/api/VideoUpload/upload-chunk";

				using var form = new MultipartFormDataContent();

				// Add form fields
				form.Add(new StringContent(sessionId.ToString()), "SessionId");
				form.Add(new StringContent(chunkNumber.ToString()), "ChunkNumber");
				form.Add(new StringContent(totalChunks.ToString()), "TotalChunks");
				form.Add(new StringContent(chunkHash), "ChunkHash");
				form.Add(new StringContent(totalVideoSize.ToString()), "TotalVideoSize");

				// Add chunk file
				var fileContent = new ByteArrayContent(chunkData);
				fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
				form.Add(fileContent, "ChunkFile", $"chunk_{chunkNumber:D4}.bin");

				var response = await _httpClient.PostAsync(endpoint, form, cancellationToken);

				var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);

				if (!response.IsSuccessStatusCode)
				{
					_logger.LogError(
						"Chunk upload failed - Status: {StatusCode}, Response: {Response}",
						response.StatusCode,
						responseContent);
					return null;
				}

				var result = JsonSerializer.Deserialize<ApiResult<UploadVideoChunkResponse>>(
					responseContent,
					new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

				return result?.Data;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Error uploading chunk {ChunkNumber}", chunkNumber);
				return null;
			}
		}

		private async Task<byte[]> ReadChunkAsync(
			Stream stream,
			int chunkSize,
			CancellationToken cancellationToken)
		{
			var buffer = new byte[chunkSize];
			var bytesRead = await stream.ReadAsync(buffer, 0, chunkSize, cancellationToken);

			if (bytesRead < chunkSize)
			{
				// Last chunk - resize array
				Array.Resize(ref buffer, bytesRead);
			}

			return buffer;
		}
	}
}
