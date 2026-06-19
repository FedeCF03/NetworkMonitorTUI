namespace NetworkMonitor.Core.Models;

public enum AnomalySeverity
{
    LOW,
    MEDIUM,
    HIGH,
    CRITICAL
}

public class Anomaly
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string AnomalyType { get; set; } = string.Empty;
    public AnomalySeverity Severity { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? DeviceMac { get; set; }
    public string? DeviceIp { get; set; }
    public string? Details { get; set; }
    public bool Acknowledged { get; set; }
}
