using NetworkMonitor.Analyzer;
using NetworkMonitor.Capture;
using NetworkMonitor.Core.Models;
using NetworkMonitor.Infrastructure.Data;
using NetworkMonitor.Notifications;
using NetworkMonitor.Presentation;

namespace NetworkMonitor.App;

public class NetworkViewService : INetworkViewService, IDisposable
{
    private readonly DeviceRepository _devices;
    private readonly TrafficLogRepository _traffic;
    private readonly DnsQueryRepository _dns;
    private readonly AnomalyRepository _anomalies;
    private readonly Notifier _notifier;
    private readonly AnomalyDetector _analyzer;
    private readonly string? _initialInterface;
    private PacketCapture? _capture;

    public bool IsCapturing => _capture != null && _capture.IsRunning;

    public NetworkViewService(
        DeviceRepository devices,
        TrafficLogRepository traffic,
        DnsQueryRepository dns,
        AnomalyRepository anomalies,
        AnomalyDetector analyzer,
        Notifier notifier,
        MonitorConfig config)
    {
        _devices = devices;
        _traffic = traffic;
        _dns = dns;
        _anomalies = anomalies;
        _analyzer = analyzer;
        _notifier = notifier;
        _initialInterface = config.CaptureInterface;

        _capture = new PacketCapture(_devices, _traffic, _dns, _initialInterface);
        _analyzer.AnomalyDetected += OnAnomalyDetected;
    }

    private void OnAnomalyDetected(Anomaly anomaly)
    {
        _ = _notifier.SendNotificationAsync(anomaly);
    }

    public void StartCapture()
    {
        _capture?.Start();
        _analyzer.Start();
    }

    public void StopCapture()
    {
        _capture?.Stop();
        _analyzer.Stop();
    }

    public IReadOnlyList<InterfaceInfo> GetAvailableInterfaces()
    {
        if (_capture == null) return Array.Empty<InterfaceInfo>();
        return _capture.GetAvailableInterfaces()
            .Select(i => new InterfaceInfo(i.Name, i.Description))
            .ToList();
    }

    public void SelectInterface(string interfaceName)
    {
        var wasRunning = _capture?.IsRunning ?? false;
        _capture?.Stop();
        _capture?.Dispose();
        _capture = new PacketCapture(_devices, _traffic, _dns, interfaceName);
        if (wasRunning) _capture.Start();
    }

    public IReadOnlyList<Device> GetDevices() => _devices.GetAll();

    public IReadOnlyList<Anomaly> GetRecentAnomalies(int limit) => _anomalies.GetRecent(limit);

    public IReadOnlyList<TrafficLog> GetRecentTraffic(int limit) => _traffic.GetRecent(limit);

    public IReadOnlyList<DnsQuery> GetRecentDnsQueries(int limit) => _dns.GetRecent(limit);

    public int GetTrafficCount(int lastHours) => _traffic.GetCount(lastHours);

    public int GetAnomalyCount(bool unacknowledgedOnly) => _anomalies.GetCount(unacknowledgedOnly);

    public void MarkDeviceKnown(string mac) => _devices.MarkKnown(mac);

    public void AcknowledgeAnomaly(int id) => _anomalies.Acknowledge(id);

    public void Dispose()
    {
        _analyzer.AnomalyDetected -= OnAnomalyDetected;
        _capture?.Dispose();
    }
}