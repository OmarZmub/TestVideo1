using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TestVideo.Models;

namespace TestVideo.Services
{
	public interface IVideoUploadService
	{
		Task<UploadSession> UploadVideoAsync(
			string videoFilePath,
			Guid sessionId,
			int chunkSizeInMB = 5,
			CancellationToken cancellationToken = default);

		Task<UploadVideoChunkResponse?> UploadChunkAsync(
			Guid sessionId,
			int chunkNumber,
			int totalChunks,
			byte[] chunkData,
			string chunkHash,
			long totalVideoSize,
			CancellationToken cancellationToken = default);
	}
}
