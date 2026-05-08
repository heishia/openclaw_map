using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace ClawManager.Services;

public static class WinApiHelper
{
	public const int SW_HIDE = 0;

	public const int SW_SHOW = 5;

	public const int SW_MINIMIZE = 6;

	public const int SW_RESTORE = 9;

	private const int GWL_EXSTYLE = -20;

	private const int WS_EX_APPWINDOW = 262144;

	private const int WS_EX_TOOLWINDOW = 128;

	public const uint WM_QUIT = 18u;

	private static readonly nint HWND_TOPMOST = new nint(-1);

	private static readonly nint HWND_NOTOPMOST = new nint(-2);

	private const uint SWP_NOMOVE = 2;

	private const uint SWP_NOSIZE = 1;

	private const uint SWP_SHOWWINDOW = 64;

	private delegate bool EnumWindowsProc(nint hWnd, nint lParam);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool SetForegroundWindow(nint hWnd);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool ShowWindow(nint hWnd, int nCmdShow);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool IsIconic(nint hWnd);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool IsWindowVisible(nint hWnd);

	[DllImport("user32.dll")]
	public static extern int GetWindowLong(nint hWnd, int nIndex);

	[DllImport("user32.dll")]
	public static extern int SetWindowLong(nint hWnd, int nIndex, int dwNewLong);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	public static extern bool PostThreadMessage(uint threadId, uint msg, nint wParam, nint lParam);

	[DllImport("user32.dll")]
	public static extern uint GetWindowThreadProcessId(nint hWnd, out uint processId);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint flags);

	[DllImport("user32.dll")]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, nint lParam);

	[DllImport("user32.dll")]
	private static extern nint GetShellWindow();

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetWindowText(nint hWnd, char[] text, int count);

	[DllImport("user32.dll", CharSet = CharSet.Unicode)]
	private static extern int GetClassName(nint hWnd, char[] className, int count);

	public static List<nint> GetTopLevelWindowsForProcess(int processId)
	{
		List<nint> windows = new List<nint>();
		nint shellWindow = GetShellWindow();
		EnumWindows(delegate(nint hWnd, nint _)
		{
			if (hWnd == shellWindow)
			{
				return true;
			}
			GetWindowThreadProcessId(hWnd, out uint windowProcessId);
			if (windowProcessId == processId && IsUserFacingWindow(hWnd))
			{
				windows.Add(hWnd);
			}
			return true;
		}, 0);
		return windows;
	}

	public static bool IsUserFacingWindow(nint hWnd)
	{
		if (hWnd == IntPtr.Zero || !IsWindowVisible(hWnd))
		{
			return false;
		}

		string title = GetWindowText(hWnd);
		string className = GetClassName(hWnd);
		if (title.Contains("QTrayIconMessageWindow", StringComparison.OrdinalIgnoreCase) ||
		    className.Contains("QTrayIconMessageWindow", StringComparison.OrdinalIgnoreCase))
		{
			return false;
		}
		return true;
	}

	private static string GetWindowText(nint hWnd)
	{
		char[] buffer = new char[256];
		int length = GetWindowText(hWnd, buffer, buffer.Length);
		return length <= 0 ? "" : new string(buffer, 0, length);
	}

	private static string GetClassName(nint hWnd)
	{
		char[] buffer = new char[256];
		int length = GetClassName(hWnd, buffer, buffer.Length);
		return length <= 0 ? "" : new string(buffer, 0, length);
	}

	public static void BringToFront(nint hWnd)
	{
		if (!IsUserFacingWindow(hWnd))
		{
			return;
		}
		ShowWindow(hWnd, SW_RESTORE);
		SetWindowPos(hWnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
		SetWindowPos(hWnd, HWND_NOTOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_SHOWWINDOW);
		SetForegroundWindow(hWnd);
	}

	public static void HideFromTaskbar(nint hWnd)
	{
		ShowWindow(hWnd, 0);
		int windowLong = GetWindowLong(hWnd, -20);
		windowLong &= -262145;
		windowLong |= 0x80;
		SetWindowLong(hWnd, -20, windowLong);
		ShowWindow(hWnd, 5);
	}
}
