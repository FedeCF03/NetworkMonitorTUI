using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Infrastructure.Data;

public class DeviceRepository
{
    private readonly IDbContextFactory<NetworkMonitorDbContext> _factory;

    public DeviceRepository(IDbContextFactory<NetworkMonitorDbContext> factory)
    {
        _factory = factory;
    }

    public void Add(string mac, string? ip, string? hostname = null)
    {
        using var context = _factory.CreateDbContext();
        var existing = context.Devices.Find(mac);

        if (existing != null)
        {
            existing.IpAddress = ip;
            existing.Hostname = hostname;
            existing.LastSeen = DateTime.Now;
            context.SaveChanges();
            return;
        }

        context.Devices.Add(new Device
        {
            MacAddress = mac,
            IpAddress = ip,
            Hostname = hostname,
            FirstSeen = DateTime.Now,
            LastSeen = DateTime.Now,
            IsKnown = false
        });
        context.SaveChanges();
    }

    public void UpdateSeen(string mac, string? ip)
    {
        using var context = _factory.CreateDbContext();
        var device = context.Devices.Find(mac);
        if (device == null) return;

        device.LastSeen = DateTime.Now;
        device.IpAddress = ip;
        context.SaveChanges();
    }

    public bool IsKnown(string mac)
    {
        using var context = _factory.CreateDbContext();
        return context.Devices
            .Where(d => d.MacAddress == mac && d.IsKnown)
            .Any();
    }

    public void MarkKnown(string mac)
    {
        using var context = _factory.CreateDbContext();
        var device = context.Devices.Find(mac);
        if (device == null) return;

        device.IsKnown = true;
        context.SaveChanges();
    }

    public List<Device> GetAll()
    {
        using var context = _factory.CreateDbContext();
        return context.Devices
            .OrderByDescending(d => d.LastSeen)
            .ToList();
    }
}