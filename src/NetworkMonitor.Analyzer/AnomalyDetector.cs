using NetworkMonitor.Core.Models;
using NetworkMonitor.Infrastructure.Data;

namespace NetworkMonitor.Analyzer;

public class AnomalyDetector : IDisposable
{
    private readonly DeviceRepository _devices;
    private readonly TrafficLogRepository _traffic;
    private readonly DnsQueryRepository _dns;
    private readonly AnomalyRepository _anomalies;
    private CancellationTokenSource? _cts;
    private Task? _detectionTask;
    private readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(30);
    private readonly TimeSpan _cleanupInterval = TimeSpan.FromHours(1);

    private static readonly TimeSpan DedupWindow = TimeSpan.FromMinutes(30);

    public event Action<Anomaly>? AnomalyDetected;

    public AnomalyDetector(
        DeviceRepository devices,
        TrafficLogRepository traffic,
        DnsQueryRepository dns,
        AnomalyRepository anomalies)
    {
        _devices = devices;
        _traffic = traffic;
        _dns = dns;
        _anomalies = anomalies;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        _detectionTask = Task.Run(() => DetectionLoop(_cts.Token));
        Console.WriteLine("[*] Detector de anomalías iniciado");
    }

    public void Stop()
    {
        _cts?.Cancel();
        _detectionTask?.Wait(TimeSpan.FromSeconds(5));
        Console.WriteLine("[*] Detector de anomalías detenido");
    }

    private async Task DetectionLoop(CancellationToken ct)
    {
        var lastCleanup = DateTime.MinValue;

        while (!ct.IsCancellationRequested)
        {
            try
            {
                CheckNewDevices();
                CheckSuspiciousHours();
                CheckSuspiciousDns();
                CheckSuspiciousPorts();

                if (DateTime.Now - lastCleanup > _cleanupInterval)
                {
                    _traffic.CleanupOlderThan(TimeSpan.FromDays(7));
                    _dns.CleanupOlderThan(TimeSpan.FromDays(7));
                    _anomalies.CleanupOlderThan(TimeSpan.FromDays(30));
                    lastCleanup = DateTime.Now;
                    Console.WriteLine("[*] Limpieza de datos completada");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[!] Error en detección: {ex.Message}");
            }

            await Task.Delay(_checkInterval, ct);
        }
    }

    private void CheckNewDevices()
    {
        var devices = _devices.GetAll();

        foreach (var device in devices)
        {
            if (device.IsKnown) continue;

            if (DateTime.Now - device.FirstSeen < TimeSpan.FromMinutes(5))
            {
                if (_anomalies.HasRecent("NEW_DEVICE", device.MacAddress, DedupWindow))
                    continue;

                var anomaly = new Anomaly
                {
                    Timestamp = DateTime.Now,
                    AnomalyType = "NEW_DEVICE",
                    Severity = AnomalySeverity.MEDIUM,
                    Description = $"Nuevo dispositivo detectado: {device.MacAddress}",
                    DeviceMac = device.MacAddress,
                    DeviceIp = device.IpAddress,
                    Details = $"Hostname: {device.Hostname ?? "N/A"}"
                };

                _anomalies.Add(anomaly.AnomalyType, anomaly.Severity, anomaly.Description,
                    anomaly.DeviceMac, anomaly.DeviceIp, anomaly.Details);
                AnomalyDetected?.Invoke(anomaly);
                Console.WriteLine($"\n[!] ALERTA: {anomaly.Description}");
            }
        }
    }

    private void CheckSuspiciousHours()
    {
        var devices = _devices.GetAll();

        foreach (var device in devices)
        {
            var unusualActivity = _traffic.GetUnusualActivityHours(device.MacAddress, 2, 5);

            if (unusualActivity.Count > 10)
            {
                if (_anomalies.HasRecent("SUSPICIOUS_HOURS", device.MacAddress, DedupWindow))
                    continue;

                var anomaly = new Anomaly
                {
                    Timestamp = DateTime.Now,
                    AnomalyType = "SUSPICIOUS_HOURS",
                    Severity = AnomalySeverity.HIGH,
                    Description = $"Actividad inusual a altas horas desde {device.MacAddress}",
                    DeviceMac = device.MacAddress,
                    DeviceIp = device.IpAddress,
                    Details = $"{unusualActivity.Count} conexiones entre 2-5 AM"
                };

                _anomalies.Add(anomaly.AnomalyType, anomaly.Severity, anomaly.Description,
                    anomaly.DeviceMac, anomaly.DeviceIp, anomaly.Details);
                AnomalyDetected?.Invoke(anomaly);
                Console.WriteLine($"\n[!] ALERTA: {anomaly.Description}");
            }
        }
    }

    private void CheckSuspiciousDns()
    {
        var devices = _devices.GetAll();

        foreach (var device in devices)
        {
            if (string.IsNullOrEmpty(device.IpAddress)) continue;

            var dnsHistory = _dns.GetDomainsByIp(device.IpAddress);

            foreach (var domain in dnsHistory)
            {
                var domainLower = domain.ToLowerInvariant();

                if (SuspiciousPatterns.DomainKeywords.Any(keyword => domainLower.Contains(keyword)))
                {
                    if (_anomalies.HasRecent("SUSPICIOUS_DNS", device.MacAddress, DedupWindow))
                        continue;

                    var anomaly = new Anomaly
                    {
                        Timestamp = DateTime.Now,
                        AnomalyType = "SUSPICIOUS_DNS",
                        Severity = AnomalySeverity.HIGH,
                        Description = $"Consulta DNS sospechosa desde {device.IpAddress}",
                        DeviceMac = device.MacAddress,
                        DeviceIp = device.IpAddress,
                        Details = $"Dominio sospechoso: {domain}"
                    };

                    _anomalies.Add(anomaly.AnomalyType, anomaly.Severity, anomaly.Description,
                        anomaly.DeviceMac, anomaly.DeviceIp, anomaly.Details);
                    AnomalyDetected?.Invoke(anomaly);
                    Console.WriteLine($"\n[!] ALERTA: {anomaly.Description}");
                }
            }
        }
    }

    private void CheckSuspiciousPorts()
    {
        var devices = _devices.GetAll();

        foreach (var device in devices)
        {
            var deviceTraffic = _traffic.GetByMac(device.MacAddress, hours: 1);

            foreach (var log in deviceTraffic)
            {
                if (SuspiciousPatterns.Ports.Contains(log.DstPort))
                {
                    if (_anomalies.HasRecent("SUSPICIOUS_PORT", device.MacAddress, DedupWindow))
                        continue;

                    var anomaly = new Anomaly
                    {
                        Timestamp = DateTime.Now,
                        AnomalyType = "SUSPICIOUS_PORT",
                        Severity = AnomalySeverity.CRITICAL,
                        Description = $"Conexión a puerto sospechoso desde {device.IpAddress}",
                        DeviceMac = device.MacAddress,
                        DeviceIp = device.IpAddress,
                        Details = $"Puerto destino: {log.DstPort}, IP destino: {log.DstIp}"
                    };

                    _anomalies.Add(anomaly.AnomalyType, anomaly.Severity, anomaly.Description,
                        anomaly.DeviceMac, anomaly.DeviceIp, anomaly.Details);
                    AnomalyDetected?.Invoke(anomaly);
                    Console.WriteLine($"\n[!] ALERTA: {anomaly.Description}");
                }
            }
        }
    }

    public void Dispose()
    {
        Stop();
        _cts?.Dispose();
    }
}