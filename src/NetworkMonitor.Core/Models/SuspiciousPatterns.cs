namespace NetworkMonitor.Core.Models;

public static class SuspiciousPatterns
{
    public static readonly string[] DomainKeywords = ["onion", "bitconnect", "mining", "crypto", "malware", "botnet"];
    public static readonly int[] Ports = [4444, 5555, 6666, 1337, 31337, 12345, 6667, 6697];

    public static bool IsDomainSuspicious(string domain)
    {
        var lower = domain.ToLowerInvariant();
        return DomainKeywords.Any(k => lower.Contains(k));
    }
}