using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ClawManager.Models;

namespace ClawManager.Services;

public class OpenClawService
{
	private readonly VpsConfig _vps;

	private static readonly string OpenClawCmd = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm", "openclaw.cmd");

	private static readonly string TailscaleExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Tailscale", "tailscale.exe");

	private static readonly string SshExe = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "OpenSSH", "ssh.exe");

	public OpenClawService(VpsConfig vps)
	{
		_vps = vps;
	}

	public async Task<CommandResult> RunLocalAsync(string args)
	{
		return await RunProcessAsync("cmd.exe", "/c \"" + OpenClawCmd + "\" " + args);
	}

	public async Task<CommandResult> RunSshAsync(string remoteCommand)
	{
		string arguments = $"-o ConnectTimeout=8 -o StrictHostKeyChecking=no {_vps.User}@{_vps.Host} \"{remoteCommand}\"";
		return await RunProcessAsync(SshExe, arguments, 30000);
	}

	public async Task<CommandResult> GetTailscaleStatusAsync()
	{
		return await RunProcessAsync(TailscaleExe, "status", 10000);
	}

	public async Task<CommandResult> TailscaleUpAsync()
	{
		return await RunProcessAsync(TailscaleExe, "up", 15000);
	}

	public async Task<CommandResult> GetNodeStatusAsync()
	{
		return await RunLocalAsync("node status");
	}

	public async Task<CommandResult> RestartNodeAsync()
	{
		CommandResult result = await RunLocalAsync("node restart");
		if (result.Success)
		{
			await Task.Delay(2000);
			HideNodeWindows();
		}
		return result;
	}

	private static void HideNodeWindows()
	{
		try
		{
			Process[] processesByName = Process.GetProcessesByName("node");
			foreach (Process process in processesByName)
			{
				try
				{
					if (!(process.MainModule?.FileName ?? "").Contains("node", StringComparison.OrdinalIgnoreCase))
					{
						continue;
					}
				}
				catch
				{
					continue;
				}
				nint mainWindowHandle = process.MainWindowHandle;
				if (mainWindowHandle != IntPtr.Zero)
				{
					WinApiHelper.ShowWindow(mainWindowHandle, 0);
				}
			}
			processesByName = Process.GetProcessesByName("cmd");
			foreach (Process process2 in processesByName)
			{
				try
				{
					nint mainWindowHandle2 = process2.MainWindowHandle;
					if (mainWindowHandle2 != IntPtr.Zero)
					{
						WinApiHelper.GetWindowThreadProcessId(mainWindowHandle2, out var processId);
						string mainWindowTitle = Process.GetProcessById((int)processId).MainWindowTitle;
						if (mainWindowTitle.Contains("openclaw", StringComparison.OrdinalIgnoreCase) || mainWindowTitle.Contains("node.cmd", StringComparison.OrdinalIgnoreCase))
						{
							WinApiHelper.ShowWindow(mainWindowHandle2, 0);
						}
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
	}

	public async Task<CommandResult> GetVpsHealthAsync()
	{
		return await RunSshAsync("openclaw health 2>&1");
	}

	public async Task<CommandResult> GetVpsNodeStatusAsync()
	{
		return await RunSshAsync("openclaw nodes status 2>&1");
	}

	public async Task<CommandResult> GetVpsDoctorAsync()
	{
		return await RunSshAsync("openclaw doctor 2>&1");
	}

	public async Task<CommandResult> PingTailscaleAsync()
	{
		return await RunProcessAsync("ping", "-n 1 -w 3000 " + _vps.TailscaleIp, 8000);
	}

	private static async Task<CommandResult> RunProcessAsync(string fileName, string arguments, int timeoutMs = 20000)
	{
		_ = 2;
		try
		{
			using Process proc = new Process();
			proc.StartInfo = new ProcessStartInfo
			{
				FileName = fileName,
				Arguments = arguments,
				UseShellExecute = false,
				RedirectStandardOutput = true,
				RedirectStandardError = true,
				CreateNoWindow = true,
				StandardOutputEncoding = Encoding.UTF8,
				StandardErrorEncoding = Encoding.UTF8
			};
			proc.Start();
			using CancellationTokenSource cts = new CancellationTokenSource(timeoutMs);
			Task<string> stdoutTask = proc.StandardOutput.ReadToEndAsync(cts.Token);
			Task<string> stderrTask = proc.StandardError.ReadToEndAsync(cts.Token);
			try
			{
				await proc.WaitForExitAsync(cts.Token);
			}
			catch (OperationCanceledException)
			{
				try
				{
					proc.Kill(entireProcessTree: true);
				}
				catch
				{
				}
				return new CommandResult(Success: false, "", "Command timed out");
			}
			string stdout = await stdoutTask;
			string text = await stderrTask;
			return new CommandResult(proc.ExitCode == 0, stdout.Trim(), text.Trim());
		}
		catch (Exception ex2)
		{
			return new CommandResult(Success: false, "", ex2.Message);
		}
	}
}
