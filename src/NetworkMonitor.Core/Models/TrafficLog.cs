namespace NetworkMonitor.Core.Models;

public class TrafficLog
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string SrcIp { get; set; } = string.Empty;
    public string DstIp { get; set; } = string.Empty;
    public int SrcPort { get; set; }
    public int DstPort { get; set; }
    public string Protocol { get; set; } = string.Empty;
    public int PacketSize { get; set; }
    public string? MacAddress { get; set; }
}
