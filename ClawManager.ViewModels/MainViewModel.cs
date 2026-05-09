using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using ClawManager.Models;
using ClawManager.Services;

namespace ClawManager.ViewModels;

public class MainViewModel : BaseViewModel
{
	private readonly ProcessService _processService;

	private readonly SetupService _setupService;

	private readonly DispatcherTimer _refreshTimer;

	private readonly string _basePath;

	private readonly AppConfig _config;

	private string _statusText = "Ready";

	private bool _isSettingUp;

	private int _setupProgress;

	private string _setupMessage = "";

	public ObservableCollection<InstanceViewModel> Instances { get; } = new ObservableCollection<InstanceViewModel>();

	public string StatusText
	{
		get
		{
			return _statusText;
		}
		private set
		{
			SetProperty(ref _statusText, value, "StatusText");
		}
	}

	public bool IsSettingUp
	{
		get
		{
			return _isSettingUp;
		}
		private set
		{
			if (SetProperty(ref _isSettingUp, value, "IsSettingUp"))
			{
				OnPropertyChanged("SetupPanelVisible");
				CommandManager.InvalidateRequerySuggested();
			}
		}
	}

	public int SetupProgress
	{
		get
		{
			return _setupProgress;
		}
		private set
		{
			SetProperty(ref _setupProgress, value, "SetupProgress");
		}
	}

	public string SetupMessage
	{
		get
		{
			return _setupMessage;
		}
		private set
		{
			SetProperty(ref _setupMessage, value, "SetupMessage");
		}
	}

	public bool NeedsSetup => Instances.Any((InstanceViewModel i) => !i.ExeExists);

	public bool SetupPanelVisible
	{
		get
		{
			if (!NeedsSetup)
			{
				return IsSettingUp;
			}
			return true;
		}
	}

	public ICommand LaunchAllCommand { get; }

	public ICommand CloseAllCommand { get; }

	public ICommand MinimizeAllCommand { get; }

	public ICommand MaximizeAllCommand { get; }

	public ICommand SetupCommand { get; }

	public ICommand AddInstanceCommand { get; }

	public MainViewModel(AppConfig config)
	{
		_config = config;
		_processService = new ProcessService();
		_setupService = new SetupService();
		_basePath = config.BasePath ?? AppDomain.CurrentDomain.BaseDirectory;
		for (int i = 1; i <= config.InstanceCount; i++)
		{
			TelegramInstance instance = new TelegramInstance(i, _basePath);
			Instances.Add(new InstanceViewModel(instance, _processService, config, DeleteInstance));
		}
		LaunchAllCommand = new RelayCommand(LaunchAll);
		CloseAllCommand = new RelayCommand(CloseAll);
		MinimizeAllCommand = new RelayCommand(MinimizeAll);
		MaximizeAllCommand = new RelayCommand(MaximizeAll);
		SetupCommand = new RelayCommand(RunSetup, () => !IsSettingUp);
		AddInstanceCommand = new RelayCommand(AddInstance);
		_refreshTimer = new DispatcherTimer
		{
			Interval = TimeSpan.FromSeconds(config.RefreshIntervalSeconds)
		};
		_refreshTimer.Tick += delegate
		{
			RefreshAll();
		};
		_refreshTimer.Start();
		RefreshAll();
		if (NeedsSetup)
		{
			SetupMessage = "Telegram.exe가 없어 자동 셋업을 시작합니다.";
			Dispatcher.CurrentDispatcher.BeginInvoke(new Action(RunSetup));
		}
	}

	private async void RunSetup()
	{
		if (IsSettingUp)
		{
			return;
		}
		IsSettingUp = true;
		Progress<(string, int)> progress = new Progress<(string, int)>(delegate((string Message, int Percent) report)
		{
			(SetupMessage, SetupProgress) = report;
		});
		try
		{
			await _setupService.SetupInstancesAsync(_basePath, _config.InstanceCount, progress);
			foreach (InstanceViewModel instance in Instances)
			{
				TelegramInstance newInstance = new TelegramInstance(instance.Index, _basePath);
				instance.UpdateInstance(newInstance);
			}
			RefreshAll();
		}
		catch (Exception ex)
		{
			SetupMessage = "설정 실패: " + ex.Message;
			MessageBox.Show("Telegram 설정 중 오류가 발생했습니다:\n" + ex.Message, "Setup Error", MessageBoxButton.OK, MessageBoxImage.Hand);
		}
		finally
		{
			IsSettingUp = false;
			CommandManager.InvalidateRequerySuggested();
		}
	}

	private async void LaunchAll()
	{
		await LaunchAllAsync();
	}

	public async Task LaunchAllAsync()
	{
		StatusText = "Launching...";
		foreach (InstanceViewModel instance in Instances)
		{
			instance.LaunchCommand.Execute(null);
			await Task.Delay(800);
		}
		RefreshAll();
	}

	public void BringRunningInstancesToFront()
	{
		StatusText = "Restoring...";
		foreach (InstanceViewModel instance in Instances)
		{
			_processService.Restore(instance.Instance);
		}
		RefreshAll();
	}

	public void MinimizeRunningInstances()
	{
		foreach (InstanceViewModel instance in Instances)
		{
			_processService.Minimize(instance.Instance);
		}
		RefreshAll();
	}

	private void MinimizeAll()
	{
		foreach (InstanceViewModel instance in Instances)
		{
			_processService.Minimize(instance.Instance);
		}
	}

	private void MaximizeAll()
	{
		foreach (InstanceViewModel instance in Instances)
		{
			_processService.Restore(instance.Instance);
		}
	}

	private async void CloseAll()
	{
		StatusText = "Closing...";
		await Task.WhenAll(Instances.Select((InstanceViewModel vm) => vm.CloseAsync()).ToArray());
		await Task.Delay(500);
		RefreshAll();
	}

	private void RefreshAll()
	{
		int num = 0;
		foreach (InstanceViewModel instance in Instances)
		{
			instance.Refresh();
			if (instance.IsRunning)
			{
				num++;
			}
		}
		StatusText = $"{num} / {Instances.Count} Running";
		OnPropertyChanged("NeedsSetup");
		OnPropertyChanged("SetupPanelVisible");
	}

	private void AddInstance()
	{
		int nextIndex = Instances.Count == 0 ? 1 : Instances.Max(instance => instance.Index) + 1;
		_setupService.CreateInstanceFromTemplate(_basePath, nextIndex);
		_config.InstanceCount = Math.Max(_config.InstanceCount, nextIndex);
		App.SaveConfig(_config);

		TelegramInstance instance = new TelegramInstance(nextIndex, _basePath);
		Instances.Add(new InstanceViewModel(instance, _processService, _config, DeleteInstance));
		RefreshAll();
	}

	private async void DeleteInstance(InstanceViewModel instance)
	{
		int maxIndex = Instances.Count == 0 ? 0 : Instances.Max(item => item.Index);
		if (instance.Index != maxIndex)
		{
			MessageBox.Show("번호가 꼬이지 않도록 마지막 인스턴스부터 삭제해 주세요.", "Delete Instance", MessageBoxButton.OK, MessageBoxImage.Information);
			return;
		}

		MessageBoxResult result = MessageBox.Show($"{instance.DisplayName}을(를) 삭제할까요?\n실행 중이면 종료한 뒤 폴더도 삭제합니다.", "Delete Instance", MessageBoxButton.YesNo, MessageBoxImage.Warning);
		if (result != MessageBoxResult.Yes)
		{
			return;
		}

		await instance.CloseAsync();
		string key = instance.Index.ToString();
		string path = instance.Instance.WorkingDirectory;
		_config.CustomNames.Remove(key);
		_config.ChatLinks.Remove(key);
		Instances.Remove(instance);
		_config.InstanceCount = Instances.Count == 0 ? 0 : Instances.Max(item => item.Index);
		App.SaveConfig(_config);

		try
		{
			if (Directory.Exists(path))
			{
				await Task.Run(() => Directory.Delete(path, recursive: true));
			}
		}
		catch (Exception ex)
		{
			MessageBox.Show("폴더 삭제 중 오류가 발생했습니다:\n" + ex.Message, "Delete Instance", MessageBoxButton.OK, MessageBoxImage.Warning);
		}
		RefreshAll();
	}

	public void StopTimer()
	{
		_refreshTimer.Stop();
	}
}
