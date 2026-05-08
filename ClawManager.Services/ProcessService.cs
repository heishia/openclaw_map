using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ClawManager.Models;

namespace ClawManager.Services;

public class ProcessService
{
	private readonly HashSet<nint> _hiddenWindows = new HashSet<nint>();

	public bool IsRunning(TelegramInstance instance)
	{
		return GetProcess(instance) != null;
	}

	public async void Launch(TelegramInstance instance, string? chatLink = null)
	{
		if (!instance.ExeExists)
		{
			return;
		}
		Process process = GetProcess(instance);
		if (process != null)
		{
			nint mainWindowHandle = process.MainWindowHandle;
			if (mainWindowHandle != IntPtr.Zero && WinApiHelper.IsWindowVisible(mainWindowHandle))
			{
				Focus(instance);
				return;
			}
			try
			{
				process.Kill();
				await Task.Delay(500);
			}
			catch
			{
			}
		}
		Process.Start(new ProcessStartInfo
		{
			FileName = instance.ExePath,
			WorkingDirectory = instance.WorkingDirectory,
			UseShellExecute = true
		});
		await Task.Delay(3000);
		HideFromTaskbar(instance);
		if (!string.IsNullOrWhiteSpace(chatLink))
		{
			string tgLink = ToTelegramLink(chatLink);
			await Task.Delay(1000);
			try
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = instance.ExePath,
					Arguments = "-- \"" + tgLink + "\"",
					WorkingDirectory = instance.WorkingDirectory,
					UseShellExecute = false
				});
			}
			catch
			{
			}
		}
	}

	private static string ToTelegramLink(string input)
	{
		input = input.Trim();
		if (input.StartsWith("tg://"))
		{
			return input;
		}
		string text = input.Replace("https://t.me/", "").Replace("http://t.me/", "").Replace("t.me/", "")
			.Replace("@", "")
			.Trim('/');
		return "tg://resolve?domain=" + text;
	}

	public void Minimize(TelegramInstance instance)
	{
		Process process = GetProcess(instance);
		if (process != null)
		{
			nint mainWindowHandle = process.MainWindowHandle;
			if (mainWindowHandle != IntPtr.Zero)
			{
				WinApiHelper.ShowWindow(mainWindowHandle, 6);
			}
		}
	}

	public void Restore(TelegramInstance instance)
	{
		Process process = GetProcess(instance);
		if (process != null)
		{
			process.Refresh();
			List<nint> windows = WinApiHelper.GetTopLevelWindowsForProcess(process.Id);
			if (windows.Count == 0 && process.MainWindowHandle != IntPtr.Zero && WinApiHelper.IsUserFacingWindow(process.MainWindowHandle))
			{
				windows.Add(process.MainWindowHandle);
			}
			foreach (nint hWnd in windows.Distinct())
			{
				if (hWnd != IntPtr.Zero)
				{
					WinApiHelper.BringToFront(hWnd);
				}
			}
		}
	}

	public void Focus(TelegramInstance instance)
	{
		Process process = GetProcess(instance);
		if (process == null)
		{
			return;
		}
		nint mainWindowHandle = process.MainWindowHandle;
		if (mainWindowHandle != IntPtr.Zero)
		{
			WinApiHelper.BringToFront(mainWindowHandle);
		}
	}

	public async Task CloseAsync(TelegramInstance instance)
	{
		Process proc = GetProcess(instance);
		if (proc == null)
		{
			return;
		}
		_hiddenWindows.Remove(proc.MainWindowHandle);
		try
		{
			proc.CloseMainWindow();
			await Task.Delay(2000);
			proc.Refresh();
			if (!proc.HasExited)
			{
				WinApiHelper.PostThreadMessage((uint)proc.Threads[0].Id, 18u, IntPtr.Zero, IntPtr.Zero);
				await Task.Delay(2000);
			}
			proc.Refresh();
			if (!proc.HasExited)
			{
				proc.Kill();
			}
		}
		catch
		{
		}
	}

	public void HideFromTaskbar(TelegramInstance instance)
	{
		Process process = GetProcess(instance);
		if (process != null)
		{
			nint mainWindowHandle = process.MainWindowHandle;
			if (mainWindowHandle != IntPtr.Zero && !_hiddenWindows.Contains(mainWindowHandle))
			{
				WinApiHelper.HideFromTaskbar(mainWindowHandle);
				_hiddenWindows.Add(mainWindowHandle);
			}
		}
	}

	public Process? GetProcess(TelegramInstance instance)
	{
		string exePath = Path.GetFullPath(instance.ExePath);
		return Process.GetProcessesByName("Telegram").FirstOrDefault(delegate(Process p)
		{
			try
			{
				string text = p.MainModule?.FileName;
				return text != null && string.Equals(Path.GetFullPath(text), exePath, StringComparison.OrdinalIgnoreCase);
			}
			catch
			{
				return false;
			}
		});
	}
}
