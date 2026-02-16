namespace TestVideo.Models
{
    public class UploadVideoChunkResponse
	{
		public Guid VideoMetadataId { get; set; }
		public int UploadedChunks { get; set; }
		public int TotalChunks { get; set; }
		public decimal UploadProgress { get; set; }
		public bool IsComplete { get; set; }
		public string? Message { get; set; }
		public string? ProcessedVideoUrl { get; set; }
		public string? CloudflareVideoId { get; set; }
	}
}
