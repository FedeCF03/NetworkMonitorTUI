namespace NetworkMonitor.Core.Models;

public class Device
{
    public string MacAddress { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? Hostname { get; set; }
    public DateTime FirstSeen { get; set; }
    public DateTime LastSeen { get; set; }
    public bool IsKnown { get; set; }
}
