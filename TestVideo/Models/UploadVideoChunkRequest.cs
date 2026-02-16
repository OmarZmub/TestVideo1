using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TestVideo.Models
{
	public class UploadVideoChunkRequest
	{
		public Guid SessionId { get; set; }
		public int ChunkNumber { get; set; }
		public int TotalChunks { get; set; }
		public string ChunkHash { get; set; } = string.Empty;
		public long TotalVideoSize { get; set; }
	}
	public class ApiResult<T>
	{
		public bool IsSuccess { get; set; }
		public T? Data { get; set; }
		public string? Error { get; set; }
		public List<string>? Errors { get; set; }
	}
}
