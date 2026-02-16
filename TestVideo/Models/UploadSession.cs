namespace TestVideo.Models
{
    public class UploadSession
	{
		public Guid SessionId { get; set; }
		public string VideoFilePath { get; set; } = string.Empty;
		public long TotalFileSize { get; set; }
		public int ChunkSize { get; set; }
		public int TotalChunks { get; set; }
		public int UploadedChunks { get; set; }
		public DateTime StartTime { get; set; }
		public DateTime? EndTime { get; set; }
		public bool IsCompleted { get; set; }
		public bool HasErrors { get; set; }
		public List<string> Errors { get; set; } = new();

		public TimeSpan GetElapsedTime()
		{
			return (EndTime ?? DateTime.UtcNow) - StartTime;
		}

		public double GetUploadSpeed()
		{
			var elapsed = GetElapsedTime().TotalSeconds;
			if (elapsed == 0) return 0;
			return (TotalFileSize / 1024.0 / 1024.0) / elapsed; // MB/s
		}
	}
}
