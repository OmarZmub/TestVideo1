using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TestVideo.Models;
using TestVideo.Services;

class Program
{
	static async Task Main(string[] args)
	{
		// Build configuration
		var configuration = new ConfigurationBuilder()
			.SetBasePath(Directory.GetCurrentDirectory())
			.AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
			.Build();

		// Build host
		var host = Host.CreateDefaultBuilder(args)
			.ConfigureServices((context, services) =>
			{
				// Register HttpClient
				services.AddHttpClient<IVideoUploadService, VideoUploadService>();

				// Register configuration
				services.AddSingleton<IConfiguration>(configuration);

				// Register services
				services.AddTransient<IVideoUploadService, VideoUploadService>();

				// Configure logging
				services.AddLogging(builder =>
				{
					builder.AddConsole();
					builder.SetMinimumLevel(LogLevel.Information);
				});
			})
			.Build();

		// Run the application
		await RunApplication(host);
	}

	static async Task RunApplication(IHost host)
	{
		var logger = host.Services.GetRequiredService<ILogger<Program>>();
		var videoUploadService = host.Services.GetRequiredService<IVideoUploadService>();

		Console.WriteLine("═══════════════════════════════════════════════════");
		Console.WriteLine("       Video Upload Tester - Mobile Simulator      ");
		Console.WriteLine("═══════════════════════════════════════════════════");
		Console.WriteLine();

		while (true)
		{
			Console.WriteLine("Choose an option:");
			Console.WriteLine("1. Upload a video");
			Console.WriteLine("2. Upload with custom chunk size");
			Console.WriteLine("3. Simulate multiple uploads");
			Console.WriteLine("4. Exit");
			Console.Write("\nEnter your choice (1-4): ");

			var choice = Console.ReadLine();

			switch (choice)
			{
				case "1":
					await UploadSingleVideo(videoUploadService, logger);
					break;
				case "2":
					await UploadWithCustomChunkSize(videoUploadService, logger);
					break;
				case "3":
					await SimulateMultipleUploads(videoUploadService, logger);
					break;
				case "4":
					Console.WriteLine("\n👋 Goodbye!");
					return;
				default:
					Console.WriteLine("\n❌ Invalid choice. Please try again.\n");
					break;
			}

			Console.WriteLine("\n" + new string('─', 50) + "\n");
		}
	}

	static async Task UploadSingleVideo(
		IVideoUploadService videoUploadService,
		ILogger logger)
	{
		try
		{
			Console.Write("\nEnter video file path: ");
			var videoPath = Console.ReadLine()?.Trim().Trim('"');

			if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
			{
				Console.WriteLine("❌ Invalid file path!");
				return;
			}

			Console.Write("Enter Session ID (press Enter to generate new): ");
			var sessionIdInput = Console.ReadLine()?.Trim();

			var sessionId = string.IsNullOrEmpty(sessionIdInput)
				? Guid.NewGuid()
				: Guid.Parse(sessionIdInput);

			Console.WriteLine($"\n📤 Starting upload...");
			Console.WriteLine($"Session ID: {sessionId}");
			Console.WriteLine($"File: {Path.GetFileName(videoPath)}");
			Console.WriteLine();

			var session = await videoUploadService.UploadVideoAsync(
				videoPath,
				sessionId,
				chunkSizeInMB: 5);

			PrintUploadSummary(session);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Upload failed");
			Console.WriteLine($"\n❌ Error: {ex.Message}");
		}
	}

	static async Task UploadWithCustomChunkSize(
		IVideoUploadService videoUploadService,
		ILogger logger)
	{
		try
		{
			Console.Write("\nEnter video file path: ");
			var videoPath = Console.ReadLine()?.Trim().Trim('"');

			if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
			{
				Console.WriteLine("❌ Invalid file path!");
				return;
			}

			Console.Write("Enter chunk size in MB (default 5): ");
			var chunkSizeInput = Console.ReadLine()?.Trim();
			var chunkSize = string.IsNullOrEmpty(chunkSizeInput) ? 5 : int.Parse(chunkSizeInput);

			var sessionId = Guid.NewGuid();

			Console.WriteLine($"\n📤 Starting upload with {chunkSize} MB chunks...");
			Console.WriteLine($"Session ID: {sessionId}");
			Console.WriteLine($"File: {Path.GetFileName(videoPath)}");
			Console.WriteLine();

			var session = await videoUploadService.UploadVideoAsync(
				videoPath,
				sessionId,
				chunkSizeInMB: chunkSize);

			PrintUploadSummary(session);
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Upload failed");
			Console.WriteLine($"\n❌ Error: {ex.Message}");
		}
	}

	static async Task SimulateMultipleUploads(
		IVideoUploadService videoUploadService,
		ILogger logger)
	{
		try
		{
			Console.Write("\nEnter video file path: ");
			var videoPath = Console.ReadLine()?.Trim().Trim('"');

			if (string.IsNullOrEmpty(videoPath) || !File.Exists(videoPath))
			{
				Console.WriteLine("❌ Invalid file path!");
				return;
			}

			Console.Write("How many uploads to simulate? ");
			var countInput = Console.ReadLine()?.Trim();
			var count = string.IsNullOrEmpty(countInput) ? 3 : int.Parse(countInput);

			Console.Write("Delay between uploads (seconds, default 2): ");
			var delayInput = Console.ReadLine()?.Trim();
			var delay = string.IsNullOrEmpty(delayInput) ? 2 : int.Parse(delayInput);

			Console.WriteLine($"\n📤 Simulating {count} uploads...\n");

			var sessions = new List<UploadSession>();

			for (int i = 1; i <= count; i++)
			{
				var sessionId = Guid.NewGuid();
				Console.WriteLine($"Upload {i}/{count} - Session: {sessionId}");

				var session = await videoUploadService.UploadVideoAsync(
					videoPath,
					sessionId,
					chunkSizeInMB: 5);

				sessions.Add(session);

				if (i < count)
				{
					Console.WriteLine($"\n⏳ Waiting {delay} seconds before next upload...\n");
					await Task.Delay(TimeSpan.FromSeconds(delay));
				}
			}

			Console.WriteLine("\n" + new string('═', 50));
			Console.WriteLine("           MULTIPLE UPLOAD SUMMARY");
			Console.WriteLine(new string('═', 50));

			var successCount = sessions.Count(s => s.IsCompleted && !s.HasErrors);
			var failedCount = sessions.Count - successCount;
			var avgSpeed = sessions.Average(s => s.GetUploadSpeed());
			var totalTime = sessions.Sum(s => s.GetElapsedTime().TotalSeconds);

			Console.WriteLine($"Total Uploads:     {count}");
			Console.WriteLine($"Successful:        {successCount} ✅");
			Console.WriteLine($"Failed:            {failedCount} ❌");
			Console.WriteLine($"Average Speed:     {avgSpeed:F2} MB/s");
			Console.WriteLine($"Total Time:        {TimeSpan.FromSeconds(totalTime):hh\\:mm\\:ss}");
			Console.WriteLine(new string('═', 50));
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "Simulation failed");
			Console.WriteLine($"\n❌ Error: {ex.Message}");
		}
	}

	static void PrintUploadSummary(UploadSession session)
	{
		Console.WriteLine("\n" + new string('═', 50));
		Console.WriteLine("              UPLOAD SUMMARY");
		Console.WriteLine(new string('═', 50));
		Console.WriteLine($"Session ID:        {session.SessionId}");
		Console.WriteLine($"File:              {Path.GetFileName(session.VideoFilePath)}");
		Console.WriteLine($"File Size:         {session.TotalFileSize:N0} bytes ({session.TotalFileSize / 1024.0 / 1024.0:F2} MB)");
		Console.WriteLine($"Chunk Size:        {session.ChunkSize / 1024.0 / 1024.0:F2} MB");
		Console.WriteLine($"Total Chunks:      {session.TotalChunks}");
		Console.WriteLine($"Uploaded Chunks:   {session.UploadedChunks}");
		Console.WriteLine($"Duration:          {session.GetElapsedTime():hh\\:mm\\:ss\\.fff}");
		Console.WriteLine($"Upload Speed:      {session.GetUploadSpeed():F2} MB/s");
		Console.WriteLine($"Status:            {(session.IsCompleted ? "✅ Completed" : "❌ Failed")}");

		if (session.Errors.Any())
		{
			Console.WriteLine($"\nErrors:");
			foreach (var error in session.Errors)
			{
				Console.WriteLine($"  - {error}");
			}
		}

		Console.WriteLine(new string('═', 50));
	}
}
