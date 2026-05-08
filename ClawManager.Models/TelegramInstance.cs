using System.IO;

namespace ClawManager.Models;

public class TelegramInstance
{
	public int Index { get; }

	public string ExePath { get; }

	public string WorkingDirectory { get; }

	public bool ExeExists => File.Exists(ExePath);

	public TelegramInstance(int index, string basePath)
	{
		Index = index;
		WorkingDirectory = Path.Combine(basePath, index.ToString());
		ExePath = Path.Combine(WorkingDirectory, "Telegram.exe");
	}
}
