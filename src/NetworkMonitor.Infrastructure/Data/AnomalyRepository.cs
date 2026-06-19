using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Infrastructure.Data;

public class AnomalyRepository
{
    private readonly IDbContextFactory<NetworkMonitorDbContext> _factory;

    public AnomalyRepository(IDbContextFactory<NetworkMonitorDbContext> factory)
    {
        _factory = factory;
    }

    public void Add(string anomalyType, AnomalySeverity severity, string description,
                    string? deviceMac = null, string? deviceIp = null, string? details = null)
    {
        using var context = _factory.CreateDbContext();
        context.Anomalies.Add(new Anomaly
        {
            Timestamp = DateTime.Now,
            AnomalyType = anomalyType,
            Severity = severity,
            Description = description,
            DeviceMac = deviceMac,
            DeviceIp = deviceIp,
            Details = details
        });
        context.SaveChanges();
    }

    public List<Anomaly> GetRecent(int limit = 50)
    {
        using var context = _factory.CreateDbContext();
        return context.Anomalies
            .OrderByDescending(a => a.Timestamp)
            .Take(limit)
            .ToList();
    }

    public bool HasRecent(string anomalyType, string? deviceMac, TimeSpan dedupWindow)
    {
        using var context = _factory.CreateDbContext();
        var cutoff = DateTime.Now.Subtract(dedupWindow);
        return context.Anomalies
            .Any(a => a.AnomalyType == anomalyType
                   && a.DeviceMac == deviceMac
                   && a.Timestamp >= cutoff);
    }

    public int GetCount(bool unacknowledgedOnly = false)
    {
        using var context = _factory.CreateDbContext();
        return unacknowledgedOnly
            ? context.Anomalies.Count(a => !a.Acknowledged)
            : context.Anomalies.Count();
    }

    public void Acknowledge(int anomalyId)
    {
        using var context = _factory.CreateDbContext();
        var anomaly = context.Anomalies.Find(anomalyId);
        if (anomaly == null) return;

        anomaly.Acknowledged = true;
        context.SaveChanges();
    }

    public void CleanupOlderThan(TimeSpan age)
    {
        using var context = _factory.CreateDbContext();
        var cutoff = DateTime.Now.Subtract(age);
        var old = context.Anomalies.Where(a => a.Acknowledged && a.Timestamp < cutoff);
        context.Anomalies.RemoveRange(old);
        context.SaveChanges();
    }
}