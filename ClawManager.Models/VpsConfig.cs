namespace ClawManager.Models;

public class VpsConfig
{
	public string Host { get; set; } = "45.32.126.121";

	public string User { get; set; } = "root";

	public int GatewayPort { get; set; } = 18789;

	public string TailscaleIp { get; set; } = "100.86.120.3";
}
