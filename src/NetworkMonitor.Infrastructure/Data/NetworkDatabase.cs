using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Infrastructure.Data;

public class NetworkDatabase
{
    private readonly DeviceRepository _devices;
    private readonly TrafficLogRepository _traffic;
    private readonly DnsQueryRepository _dns;
    private readonly AnomalyRepository _anomalies;

    public NetworkDatabase(
        IDbContextFactory<NetworkMonitorDbContext> factory,
        DeviceRepository devices,
        TrafficLogRepository traffic,
        DnsQueryRepository dns,
        AnomalyRepository anomalies)
    {
        _devices = devices;
        _traffic = traffic;
        _dns = dns;
        _anomalies = anomalies;

        using var context = factory.CreateDbContext();
        context.Database.EnsureCreated();
    }

    public DeviceRepository Devices => _devices;
    public TrafficLogRepository Traffic => _traffic;
    public DnsQueryRepository Dns => _dns;
    public AnomalyRepository Anomalies => _anomalies;
}