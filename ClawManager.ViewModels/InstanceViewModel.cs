using System;
using System.Threading.Tasks;
using System.Windows.Input;
using ClawManager.Models;
using ClawManager.Services;

namespace ClawManager.ViewModels;

public class InstanceViewModel : BaseViewModel
{
	private readonly ProcessService _processService;

	private readonly AppConfig _config;

	private readonly Action<InstanceViewModel>? _delete;

	private bool _isRunning;

	private bool _isEditing;

	private string _editingName = "";

	private string? _customName;

	private string _chatLink = "";

	private bool _isEditingLink;

	public TelegramInstance Instance { get; private set; }

	public int Index => Instance.Index;

	public bool ExeExists => Instance.ExeExists;

	public string? CustomName
	{
		get
		{
			return _customName;
		}
		private set
		{
			if (SetProperty(ref _customName, value, "CustomName"))
			{
				OnPropertyChanged("DisplayName");
			}
		}
	}

	public string DisplayName => _customName ?? $"OpenClaw #{Instance.Index}";

	public bool IsEditing
	{
		get
		{
			return _isEditing;
		}
		set
		{
			SetProperty(ref _isEditing, value, "IsEditing");
		}
	}

	public string EditingName
	{
		get
		{
			return _editingName;
		}
		set
		{
			SetProperty(ref _editingName, value, "EditingName");
		}
	}

	public bool IsRunning
	{
		get
		{
			return _isRunning;
		}
		private set
		{
			if (SetProperty(ref _isRunning, value, "IsRunning"))
			{
				OnPropertyChanged("StatusText");
				OnPropertyChanged("StatusColor");
			}
		}
	}

	public string ChatLink
	{
		get
		{
			return _chatLink;
		}
		set
		{
			if (SetProperty(ref _chatLink, value, "ChatLink"))
			{
				_config.ChatLinks[Index.ToString()] = value;
				App.SaveConfig(_config);
				OnPropertyChanged("ChatLinkDisplay");
				OnPropertyChanged("HasChatLink");
			}
		}
	}

	public bool IsEditingLink
	{
		get
		{
			return _isEditingLink;
		}
		set
		{
			SetProperty(ref _isEditingLink, value, "IsEditingLink");
		}
	}

	public string ChatLinkDisplay
	{
		get
		{
			if (string.IsNullOrWhiteSpace(_chatLink))
			{
				return "채팅방 미지정";
			}
			string text = _chatLink.Replace("https://t.me/", "").Replace("http://t.me/", "").Replace("t.me/", "")
				.Replace("tg://resolve?domain=", "");
			return "@" + text;
		}
	}

	public bool HasChatLink => !string.IsNullOrWhiteSpace(_chatLink);

	public string StatusText
	{
		get
		{
			if (!ExeExists)
			{
				return "Not Found";
			}
			if (!IsRunning)
			{
				return "OFF";
			}
			return "ON";
		}
	}

	public string StatusColor
	{
		get
		{
			if (!ExeExists)
			{
				return "NotFound";
			}
			if (!IsRunning)
			{
				return "Stopped";
			}
			return "Running";
		}
	}

	public ICommand LaunchCommand { get; }

	public ICommand FocusCommand { get; }

	public ICommand CloseCommand { get; }

	public ICommand BeginEditCommand { get; }

	public ICommand CommitEditCommand { get; }

	public ICommand CancelEditCommand { get; }

	public ICommand ToggleLinkEditCommand { get; }

	public ICommand DeleteCommand { get; }

	public InstanceViewModel(TelegramInstance instance, ProcessService processService, AppConfig config, Action<InstanceViewModel>? delete = null)
	{
		Instance = instance;
		_processService = processService;
		_config = config;
		_delete = delete;
		if (config.CustomNames.TryGetValue(instance.Index.ToString(), out string value))
		{
			_customName = value;
		}
		if (config.ChatLinks.TryGetValue(instance.Index.ToString(), out string value2))
		{
			_chatLink = value2;
		}
		LaunchCommand = new RelayCommand(delegate
		{
			_processService.Launch(Instance, _chatLink);
		}, () => Instance.ExeExists);
		FocusCommand = new RelayCommand(delegate
		{
			_processService.Focus(Instance);
		}, () => Instance.ExeExists);
		CloseCommand = new RelayCommand(async delegate
		{
			await _processService.CloseAsync(Instance);
		}, () => Instance.ExeExists);
		BeginEditCommand = new RelayCommand((Action)delegate
		{
			EditingName = DisplayName;
			IsEditing = true;
		});
		CommitEditCommand = new RelayCommand((Action)delegate
		{
			string text = EditingName?.Trim();
			CustomName = (string.IsNullOrWhiteSpace(text) ? null : text);
			_config.CustomNames[Index.ToString()] = CustomName ?? "";
			App.SaveConfig(_config);
			IsEditing = false;
		});
		CancelEditCommand = new RelayCommand((Action)delegate
		{
			IsEditing = false;
		});
		ToggleLinkEditCommand = new RelayCommand((Action)delegate
		{
			IsEditingLink = !IsEditingLink;
		});
		DeleteCommand = new RelayCommand((Action)delegate
		{
			_delete?.Invoke(this);
		});
	}

	public void UpdateInstance(TelegramInstance newInstance)
	{
		Instance = newInstance;
		OnPropertyChanged("ExeExists");
		OnPropertyChanged("StatusText");
		OnPropertyChanged("StatusColor");
	}

	public Task CloseAsync()
	{
		return _processService.CloseAsync(Instance);
	}

	public void Refresh()
	{
		IsRunning = _processService.IsRunning(Instance);
		if (IsRunning)
		{
			_processService.HideFromTaskbar(Instance);
		}
		OnPropertyChanged("ExeExists");
		OnPropertyChanged("StatusText");
		OnPropertyChanged("StatusColor");
	}
}
