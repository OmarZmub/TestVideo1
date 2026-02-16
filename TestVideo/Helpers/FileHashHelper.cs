using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace TestVideo.Helpers
{
	public static class FileHashHelper
	{
		public static async Task<string> ComputeSHA256Async(byte[] data)
		{
			using var sha256 = SHA256.Create();
			var hashBytes = await Task.Run(() => sha256.ComputeHash(data));
			return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
		}

		public static async Task<string> ComputeSHA256Async(Stream stream)
		{
			using var sha256 = SHA256.Create();
			var hashBytes = await sha256.ComputeHashAsync(stream);
			return BitConverter.ToString(hashBytes).Replace("-", "").ToLowerInvariant();
		}
	}
}
