using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Infrastructure.Data;

public class TrafficLogRepository
{
    private readonly IDbContextFactory<NetworkMonitorDbContext> _factory;

    public TrafficLogRepository(IDbContextFactory<NetworkMonitorDbContext> factory)
    {
        _factory = factory;
    }

    public void Log(string srcIp, string dstIp, int srcPort, int dstPort,
                    string protocol, int packetSize, string? mac)
    {
        using var context = _factory.CreateDbContext();
        context.TrafficLogs.Add(new TrafficLog
        {
            Timestamp = DateTime.Now,
            SrcIp = srcIp,
            DstIp = dstIp,
            SrcPort = srcPort,
            DstPort = dstPort,
            Protocol = protocol,
            PacketSize = packetSize,
            MacAddress = mac
        });
        context.SaveChanges();
    }

    public List<TrafficLog> GetByMac(string mac, int hours = 24)
    {
        using var context = _factory.CreateDbContext();
        var cutoff = DateTime.Now.AddHours(-hours);
        return context.TrafficLogs
            .Where(t => t.MacAddress == mac && t.Timestamp >= cutoff)
            .OrderByDescending(t => t.Timestamp)
            .ToList();
    }

    public List<TrafficLog> GetUnusualActivityHours(string mac, int startHour, int endHour)
    {
        using var context = _factory.CreateDbContext();
        return context.TrafficLogs
            .Where(t => t.MacAddress == mac && t.Timestamp.Hour >= startHour && t.Timestamp.Hour <= endHour)
            .OrderByDescending(t => t.Timestamp)
            .ToList();
    }

    public List<TrafficLog> GetRecent(int limit = 100)
    {
        using var context = _factory.CreateDbContext();
        return context.TrafficLogs
            .OrderByDescending(t => t.Timestamp)
            .Take(limit)
            .ToList();
    }

    public int GetCount(int lastHours = 1)
    {
        using var context = _factory.CreateDbContext();
        var cutoff = DateTime.Now.AddHours(-lastHours);
        return context.TrafficLogs
            .Count(t => t.Timestamp >= cutoff);
    }

    public void CleanupOlderThan(TimeSpan age)
    {
        using var context = _factory.CreateDbContext();
        var cutoff = DateTime.Now.Subtract(age);
        var old = context.TrafficLogs.Where(t => t.Timestamp < cutoff);
        context.TrafficLogs.RemoveRange(old);
        context.SaveChanges();
    }
}