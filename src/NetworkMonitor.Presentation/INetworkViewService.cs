using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Presentation;

public record InterfaceInfo(string Name, string Description);

public interface INetworkViewService
{
    bool IsCapturing { get; }
    void StartCapture();
    void StopCapture();
    IReadOnlyList<InterfaceInfo> GetAvailableInterfaces();
    void SelectInterface(string interfaceName);

    IReadOnlyList<Device> GetDevices();
    IReadOnlyList<Anomaly> GetRecentAnomalies(int limit);
    IReadOnlyList<TrafficLog> GetRecentTraffic(int limit);
    IReadOnlyList<DnsQuery> GetRecentDnsQueries(int limit);
    int GetTrafficCount(int lastHours);
    int GetAnomalyCount(bool unacknowledgedOnly);

    void MarkDeviceKnown(string mac);
    void AcknowledgeAnomaly(int id);
}