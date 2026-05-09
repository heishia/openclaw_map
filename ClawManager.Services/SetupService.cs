using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ClawManager.Services;

public class SetupService
{
	private const string DownloadUrl = "https://telegram.org/dl/desktop/win64_portable";

	public void CreateInstanceFromTemplate(string basePath, int index)
	{
		string targetPath = Path.Combine(basePath, index.ToString());
		if (File.Exists(Path.Combine(targetPath, "Telegram.exe")))
		{
			return;
		}

		string? templatePath = Directory.Exists(basePath)
			? Directory.GetDirectories(basePath)
				.Where(path => int.TryParse(Path.GetFileName(path), out _))
				.OrderBy(path => int.Parse(Path.GetFileName(path)))
				.FirstOrDefault(path => File.Exists(Path.Combine(path, "Telegram.exe")))
			: null;

		if (templatePath == null)
		{
			Directory.CreateDirectory(targetPath);
			return;
		}

		Directory.CreateDirectory(targetPath);
		foreach (string file in Directory.GetFiles(templatePath))
		{
			string name = Path.GetFileName(file);
			if (name.Equals("log.txt", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			File.Copy(file, Path.Combine(targetPath, name), overwrite: true);
		}

		foreach (string directory in Directory.GetDirectories(templatePath))
		{
			string name = Path.GetFileName(directory);
			if (name.Equals("tdata", StringComparison.OrdinalIgnoreCase) || name.Equals("tupdates", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			CopyDirectory(directory, Path.Combine(targetPath, name));
		}
	}

	private static void CopyDirectory(string source, string destination)
	{
		Directory.CreateDirectory(destination);
		foreach (string file in Directory.GetFiles(source))
		{
			File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), overwrite: true);
		}
		foreach (string directory in Directory.GetDirectories(source))
		{
			CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
		}
	}

	public async Task SetupInstancesAsync(string basePath, int instanceCount, IProgress<(string Message, int Percent)> progress, CancellationToken ct = default(CancellationToken))
	{
		string zipPath = Path.Combine(Path.GetTempPath(), "telegram_portable.zip");
		string extractPath = Path.Combine(Path.GetTempPath(), "claw_telegram_extract");
		try
		{
			Directory.CreateDirectory(basePath);
			progress.Report(("Telegram Desktop 다운로드 중...", 5));
			using HttpClient http = new HttpClient
			{
				Timeout = TimeSpan.FromMinutes(5.0)
			};
			using HttpResponseMessage response = await http.GetAsync("https://telegram.org/dl/desktop/win64_portable", HttpCompletionOption.ResponseHeadersRead, ct);
			response.EnsureSuccessStatusCode();
			long totalBytes = response.Content.Headers.ContentLength ?? (-1);
			await using Stream contentStream = await response.Content.ReadAsStreamAsync(ct);
			await using FileStream fileStream = File.Create(zipPath);
			byte[] buffer = new byte[81920];
			long downloaded = 0L;
			while (true)
			{
				int num;
				int bytesRead = (num = await contentStream.ReadAsync(buffer, ct));
				if (num <= 0)
				{
					break;
				}
				await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), ct);
				downloaded += bytesRead;
				if (totalBytes > 0)
				{
					int item = (int)(downloaded * 40 / totalBytes) + 5;
					double value = (double)downloaded / 1048576.0;
					double value2 = (double)totalBytes / 1048576.0;
					progress.Report(($"다운로드 중... {value:F1} / {value2:F1} MB", item));
				}
			}
			fileStream.Close();
			progress.Report(("압축 해제 중...", 50));
			if (Directory.Exists(extractPath))
			{
				Directory.Delete(extractPath, recursive: true);
			}
			ZipFile.ExtractToDirectory(zipPath, extractPath);
			string telegramExe = Directory.GetFiles(extractPath, "Telegram.exe", SearchOption.AllDirectories).FirstOrDefault() ?? throw new FileNotFoundException("다운로드된 파일에서 Telegram.exe를 찾을 수 없습니다.");
			string directoryName = Path.GetDirectoryName(telegramExe) ?? throw new DirectoryNotFoundException("Telegram.exe 폴더를 찾을 수 없습니다.");
			for (int i = 1; i <= instanceCount; i++)
			{
				ct.ThrowIfCancellationRequested();
				int item2 = 50 + i * 45 / instanceCount;
				progress.Report(($"인스턴스 {i}/{instanceCount} 설정 중...", item2));
				string text = Path.Combine(basePath, i.ToString());
				Directory.CreateDirectory(text);
				string[] files = Directory.GetFiles(directoryName);
				foreach (string text2 in files)
				{
					string destFileName = Path.Combine(text, Path.GetFileName(text2));
					File.Copy(text2, destFileName, overwrite: true);
				}
			}
			progress.Report(("설정 완료!", 100));
		}
		finally
		{
			if (File.Exists(zipPath))
			{
				try
				{
					File.Delete(zipPath);
				}
				catch
				{
				}
			}
			if (Directory.Exists(extractPath))
			{
				try
				{
					Directory.Delete(extractPath, recursive: true);
				}
				catch
				{
				}
			}
		}
	}
}
