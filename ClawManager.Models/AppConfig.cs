using System.Collections.Generic;

namespace ClawManager.Models;

public class AppConfig
{
	public int InstanceCount { get; set; } = 5;

	public double RefreshIntervalSeconds { get; set; } = 3.0;

	public string? BasePath { get; set; }

	public Dictionary<string, string> CustomNames { get; set; } = new Dictionary<string, string>();

	public Dictionary<string, string> ChatLinks { get; set; } = new Dictionary<string, string>();

	public VpsConfig Vps { get; set; } = new VpsConfig();
}
