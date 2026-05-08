using System;
using System.Threading.Tasks;
using System.Windows.Input;
using ClawManager.Models;
using ClawManager.Services;

namespace ClawManager.ViewModels;

public class NodeViewModel : BaseViewModel
{
	private readonly OpenClawService _clawService;

	private string _tailscaleStatus = "—";

	private string _tailscaleColor = "Stopped";

	private bool _tailscaleConnected;

	private string _nodeStatus = "—";

	private string _nodeColor = "Stopped";

	private string _gatewayStatus = "—";

	private string _gatewayColor = "Stopped";

	private string _vpsNodesInfo = "";

	private string _statusMessage = "Refresh를 눌러 상태를 확인하세요";

	public string TailscaleStatus
	{
		get
		{
			return _tailscaleStatus;
		}
		private set
		{
			SetProperty(ref _tailscaleStatus, value, "TailscaleStatus");
		}
	}

	public string TailscaleColor
	{
		get
		{
			return _tailscaleColor;
		}
		private set
		{
			SetProperty(ref _tailscaleColor, value, "TailscaleColor");
		}
	}

	public bool TailscaleConnected
	{
		get
		{
			return _tailscaleConnected;
		}
		private set
		{
			SetProperty(ref _tailscaleConnected, value, "TailscaleConnected");
		}
	}

	public string NodeStatus
	{
		get
		{
			return _nodeStatus;
		}
		private set
		{
			SetProperty(ref _nodeStatus, value, "NodeStatus");
		}
	}

	public string NodeColor
	{
		get
		{
			return _nodeColor;
		}
		private set
		{
			SetProperty(ref _nodeColor, value, "NodeColor");
		}
	}

	public string GatewayStatus
	{
		get
		{
			return _gatewayStatus;
		}
		private set
		{
			SetProperty(ref _gatewayStatus, value, "GatewayStatus");
		}
	}

	public string GatewayColor
	{
		get
		{
			return _gatewayColor;
		}
		private set
		{
			SetProperty(ref _gatewayColor, value, "GatewayColor");
		}
	}

	public string VpsNodesInfo
	{
		get
		{
			return _vpsNodesInfo;
		}
		private set
		{
			SetProperty(ref _vpsNodesInfo, value, "VpsNodesInfo");
		}
	}

	public string StatusMessage
	{
		get
		{
			return _statusMessage;
		}
		private set
		{
			SetProperty(ref _statusMessage, value, "StatusMessage");
		}
	}

	public ICommand ConnectTailscaleCommand { get; }

	public ICommand RestartNodeCommand { get; }

	public ICommand CheckGatewayCommand { get; }

	public ICommand RefreshAllCommand { get; }

	public ICommand RunDoctorCommand { get; }

	public NodeViewModel(AppConfig config)
	{
		_clawService = new OpenClawService(config.Vps);
		ConnectTailscaleCommand = new RelayCommand(ConnectTailscale);
		RestartNodeCommand = new RelayCommand(RestartNode);
		CheckGatewayCommand = new RelayCommand(CheckGateway);
		RefreshAllCommand = new RelayCommand(RefreshAll);
		RunDoctorCommand = new RelayCommand(RunDoctor);
	}

	private async void RefreshAll()
	{
		StatusMessage = "상태 확인 중...";
		try
		{
			await Task.WhenAll(RefreshTailscale(), RefreshNode(), RefreshGateway());
			StatusMessage = $"마지막 확인: {DateTime.Now:HH:mm:ss}";
		}
		catch
		{
			StatusMessage = "일부 확인 실패";
		}
	}

	private async Task RefreshTailscale()
	{
		CommandResult commandResult = await _clawService.GetTailscaleStatusAsync();
		if (!commandResult.Success)
		{
			TailscaleStatus = "Disconnected";
			TailscaleColor = "Stopped";
			TailscaleConnected = false;
			return;
		}
		string output = commandResult.Output;
		if (output.Contains("offline") || output.Contains("NoState") || output.Contains("starting"))
		{
			TailscaleStatus = "Disconnected";
			TailscaleColor = "Stopped";
			TailscaleConnected = false;
			return;
		}
		CommandResult commandResult2 = await _clawService.PingTailscaleAsync();
		if (commandResult2.Success && !commandResult2.Output.Contains("timed out") && !commandResult2.Output.Contains("100% loss"))
		{
			TailscaleStatus = "Connected";
			TailscaleColor = "Running";
			TailscaleConnected = true;
		}
		else
		{
			TailscaleStatus = "Connected (VPS unreachable)";
			TailscaleColor = "NotFound";
			TailscaleConnected = false;
		}
	}

	private async Task RefreshNode()
	{
		CommandResult commandResult = await _clawService.GetNodeStatusAsync();
		if (!commandResult.Success)
		{
			NodeStatus = "Not Installed";
			NodeColor = "NotFound";
			return;
		}
		string text = commandResult.Output + commandResult.Error;
		if (text.Contains("running", StringComparison.OrdinalIgnoreCase))
		{
			NodeStatus = "Running";
			NodeColor = "Running";
		}
		else if (text.Contains("registered", StringComparison.OrdinalIgnoreCase))
		{
			NodeStatus = "Ready";
			NodeColor = "Stopped";
		}
		else
		{
			NodeStatus = "Not Registered";
			NodeColor = "Stopped";
		}
	}

	private async Task RefreshGateway()
	{
		CommandResult commandResult = await _clawService.GetVpsHealthAsync();
		if (!commandResult.Success)
		{
			GatewayStatus = "Unreachable";
			GatewayColor = "NotFound";
			VpsNodesInfo = "VPS에 연결할 수 없습니다";
			return;
		}
		if (commandResult.Output.Contains("Telegram:", StringComparison.OrdinalIgnoreCase))
		{
			GatewayStatus = "Running";
			GatewayColor = "Running";
		}
		else
		{
			GatewayStatus = "Error";
			GatewayColor = "NotFound";
		}
		CommandResult commandResult2 = await _clawService.GetVpsNodeStatusAsync();
		if (commandResult2.Success)
		{
			VpsNodesInfo = commandResult2.Output;
			if (VpsNodesInfo.Contains("Connected: 1"))
			{
				NodeColor = "Running";
			}
		}
	}

	private async void ConnectTailscale()
	{
		StatusMessage = "Tailscale 연결 중...";
		CommandResult commandResult = await _clawService.TailscaleUpAsync();
		if (commandResult.Success)
		{
			StatusMessage = "Tailscale 연결됨";
			await Task.Delay(2000);
			await RefreshTailscale();
		}
		else
		{
			StatusMessage = "연결 실패: " + commandResult.Error;
		}
	}

	private async void RestartNode()
	{
		StatusMessage = "노드 재시작 중...";
		CommandResult commandResult = await _clawService.RestartNodeAsync();
		StatusMessage = (commandResult.Success ? "노드 재시작 완료" : ("실패: " + commandResult.Output + " " + commandResult.Error));
		await Task.Delay(2000);
		await RefreshNode();
	}

	private async void CheckGateway()
	{
		StatusMessage = "게이트웨이 확인 중...";
		await RefreshGateway();
		StatusMessage = "게이트웨이: " + GatewayStatus;
	}

	private async void RunDoctor()
	{
		StatusMessage = "Doctor 실행 중...";
		CommandResult commandResult = await _clawService.GetVpsDoctorAsync();
		VpsNodesInfo = (commandResult.Success ? commandResult.Output : ("실패: " + commandResult.Error));
		StatusMessage = "Doctor 완료";
	}

	public void StopTimer()
	{
	}
}
