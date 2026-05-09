using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Imaging;
using ClawManager.Models;
using ClawManager.ViewModels;
using ClawManager.Views;

namespace ClawManager;

public class App : Application
{
	private const string AppUserModelId = "OpenClaw.Map.ClawManager";

	private static readonly string InstallConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

	private static readonly string UserConfigDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClawManager");

	private static readonly string ConfigPath = Path.Combine(UserConfigDirectory, "appsettings.json");

	private static readonly string DefaultBasePath = Path.Combine(UserConfigDirectory, "Instances");

	private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
	{
		WriteIndented = true
	};

	protected override void OnStartup(StartupEventArgs e)
	{
		base.OnStartup(e);
		SetCurrentProcessExplicitAppUserModelID(AppUserModelId);
		AppConfig config = LoadConfig();
		MainViewModel dataContext = new MainViewModel(config);
		NodeViewModel nodeViewModel = new NodeViewModel(config);
		MainWindow mainWindow = new MainWindow
		{
			DataContext = dataContext
		};
		mainWindow.SetNodeViewModel(nodeViewModel);
		SetWindowIcon(mainWindow);
		base.MainWindow = mainWindow;
		mainWindow.Show();
	}

	[DllImport("shell32.dll", SetLastError = true)]
	private static extern int SetCurrentProcessExplicitAppUserModelID([MarshalAs(UnmanagedType.LPWStr)] string appId);

	public static AppConfig LoadConfig()
	{
		AppConfig config = LoadConfigFrom(InstallConfigPath) ?? new AppConfig();
		AppConfig? userConfig = LoadConfigFrom(ConfigPath);
		if (userConfig == null)
		{
			if (string.IsNullOrWhiteSpace(config.BasePath))
			{
				config.BasePath = DefaultBasePath;
			}
			return config;
		}
		if (userConfig.InstanceCount > 0)
		{
			config.InstanceCount = userConfig.InstanceCount;
		}
		if (userConfig.RefreshIntervalSeconds > 0)
		{
			config.RefreshIntervalSeconds = userConfig.RefreshIntervalSeconds;
		}
		config.BasePath = string.IsNullOrWhiteSpace(userConfig.BasePath) ? config.BasePath : userConfig.BasePath;
		config.CustomNames = userConfig.CustomNames ?? config.CustomNames;
		config.ChatLinks = userConfig.ChatLinks ?? config.ChatLinks;
		config.Vps = userConfig.Vps ?? config.Vps;
		if (string.IsNullOrWhiteSpace(config.BasePath))
		{
			config.BasePath = DefaultBasePath;
		}
		return config;
	}

	private static AppConfig? LoadConfigFrom(string path)
	{
		if (!File.Exists(path))
		{
			return null;
		}
		try
		{
			return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(path), JsonOptions);
		}
		catch
		{
			return null;
		}
	}

	public static void SaveConfig(AppConfig config)
	{
		try
		{
			Directory.CreateDirectory(UserConfigDirectory);
			string contents = JsonSerializer.Serialize(config, JsonOptions);
			File.WriteAllText(ConfigPath, contents);
		}
		catch
		{
		}
	}

	private static void SetWindowIcon(Window window)
	{
		string text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "claw_icon.png");
		if (!File.Exists(text))
		{
			text = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app.ico");
			if (!File.Exists(text))
			{
				return;
			}
		}
		try
		{
			BitmapImage bitmapImage = new BitmapImage();
			bitmapImage.BeginInit();
			bitmapImage.UriSource = new Uri(text, UriKind.Absolute);
			bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
			bitmapImage.EndInit();
			bitmapImage.Freeze();
			window.Icon = bitmapImage;
		}
		catch
		{
		}
	}

	[STAThread]
	public static void Main()
	{
		App app = new App();
		app.Run();
	}
}
