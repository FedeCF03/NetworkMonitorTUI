namespace NetworkMonitor.Core.Models;

public class DnsQuery
{
    public int Id { get; set; }
    public DateTime Timestamp { get; set; }
    public string SrcIp { get; set; } = string.Empty;
    public string QueryDomain { get; set; } = string.Empty;
    public string QueryType { get; set; } = string.Empty;
    public bool IsSuspicious { get; set; }
}
