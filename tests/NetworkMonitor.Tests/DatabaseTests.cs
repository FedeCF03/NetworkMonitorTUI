using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetworkMonitor.Infrastructure.Data;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Tests;

public class DatabaseTests : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly NetworkDatabase _db;

    public DatabaseTests()
    {
        var path = Path.Combine(Path.GetTempPath(), $"test_db_{Guid.NewGuid()}.db");
        var services = new ServiceCollection();
        services.AddNetworkDatabase(path);
        _services = services.BuildServiceProvider();
        _db = _services.GetRequiredService<NetworkDatabase>();
    }

    [Fact]
    public void AddDevice_CreatesDevice()
    {
        _db.Devices.Add("AA:BB:CC:DD:EE:FF", "192.168.1.1");
        var devices = _db.Devices.GetAll();
        Assert.Single(devices);
        Assert.Equal("AA:BB:CC:DD:EE:FF", devices[0].MacAddress);
        Assert.Equal("192.168.1.1", devices[0].IpAddress);
        Assert.False(devices[0].IsKnown);
    }

    [Fact]
    public void IsDeviceKnown_NewDevice_ReturnsFalse()
    {
        _db.Devices.Add("AA:BB:CC:DD:EE:FF", "192.168.1.1");
        Assert.False(_db.Devices.IsKnown("AA:BB:CC:DD:EE:FF"));
    }

    [Fact]
    public void MarkDeviceKnown_SetsFlag()
    {
        _db.Devices.Add("AA:BB:CC:DD:EE:FF", "192.168.1.1");
        _db.Devices.MarkKnown("AA:BB:CC:DD:EE:FF");
        Assert.True(_db.Devices.IsKnown("AA:BB:CC:DD:EE:FF"));
    }

    [Fact]
    public void LogTraffic_StoresTrafficEntry()
    {
        _db.Traffic.Log("10.0.0.1", "10.0.0.2", 12345, 80, "TCP", 64, "AA:BB:CC:DD:EE:FF");
        var count = _db.Traffic.GetCount(1);
        Assert.Equal(1, count);
    }

    [Fact]
    public void GetRecentTraffic_ReturnsLoggedEntries()
    {
        _db.Traffic.Log("10.0.0.1", "10.0.0.2", 12345, 80, "TCP", 64, null);
        var traffic = _db.Traffic.GetRecent(10);
        Assert.Single(traffic);
        Assert.Equal("10.0.0.1", traffic[0].SrcIp);
        Assert.Equal("TCP", traffic[0].Protocol);
    }

    [Fact]
    public void LogDnsQuery_StoresEntry()
    {
        _db.Dns.Log("10.0.0.1", "google.com", "A", false);
        var queries = _db.Dns.GetRecent(10);
        Assert.Single(queries);
        Assert.Equal("google.com", queries[0].QueryDomain);
        Assert.Equal("A", queries[0].QueryType);
        Assert.False(queries[0].IsSuspicious);
    }

    [Fact]
    public void LogDnsQuery_SuspiciousDomain_SetsFlag()
    {
        _db.Dns.Log("10.0.0.1", "malware.example.com", "A", true);
        var queries = _db.Dns.GetRecent(10);
        Assert.Single(queries);
        Assert.True(queries[0].IsSuspicious);
    }

    [Fact]
    public void AddAnomaly_StoresAnomaly()
    {
        _db.Anomalies.Add("NEW_DEVICE", AnomalySeverity.MEDIUM, "Test anomaly", "AA:BB:CC:DD:EE:FF", "10.0.0.1");
        var anomalies = _db.Anomalies.GetRecent(10);
        Assert.Single(anomalies);
        Assert.Equal("NEW_DEVICE", anomalies[0].AnomalyType);
        Assert.Equal(AnomalySeverity.MEDIUM, anomalies[0].Severity);
        Assert.False(anomalies[0].Acknowledged);
    }

    [Fact]
    public void AcknowledgeAnomaly_SetsAck()
    {
        _db.Anomalies.Add("NEW_DEVICE", AnomalySeverity.MEDIUM, "Test anomaly", "AA:BB:CC:DD:EE:FF", "10.0.0.1");
        var anomalies = _db.Anomalies.GetRecent(10);
        _db.Anomalies.Acknowledge(anomalies[0].Id);

        var updated = _db.Anomalies.GetRecent(10);
        Assert.True(updated[0].Acknowledged);
    }

    [Fact]
    public void HasRecentAnomaly_NoAnomaly_ReturnsFalse()
    {
        Assert.False(_db.Anomalies.HasRecent("NEW_DEVICE", "AA:BB:CC:DD:EE:FF", TimeSpan.FromMinutes(30)));
    }

    [Fact]
    public void HasRecentAnomaly_ExistingAnomaly_ReturnsTrue()
    {
        _db.Anomalies.Add("NEW_DEVICE", AnomalySeverity.MEDIUM, "Test anomaly", "AA:BB:CC:DD:EE:FF", "10.0.0.1");
        Assert.True(_db.Anomalies.HasRecent("NEW_DEVICE", "AA:BB:CC:DD:EE:FF", TimeSpan.FromMinutes(30)));
    }

    [Fact]
    public void GetTrafficCount_NoTraffic_ReturnsZero()
    {
        var count = _db.Traffic.GetCount(1);
        Assert.Equal(0, count);
    }

    [Fact]
    public void GetAnomalyCount_UnacknowledgedOnly_Counts()
    {
        _db.Anomalies.Add("NEW_DEVICE", AnomalySeverity.MEDIUM, "Test1", "AA:BB:CC:DD:EE:FF", "10.0.0.1");
        _db.Anomalies.Add("NEW_DEVICE", AnomalySeverity.HIGH, "Test2", "11:22:33:44:55:66", "10.0.0.2");
        Assert.Equal(2, _db.Anomalies.GetCount(unacknowledgedOnly: false));
        Assert.Equal(2, _db.Anomalies.GetCount(unacknowledgedOnly: true));

        var anomalies = _db.Anomalies.GetRecent(10);
        _db.Anomalies.Acknowledge(anomalies[0].Id);
        Assert.Equal(1, _db.Anomalies.GetCount(unacknowledgedOnly: true));
    }

    public void Dispose()
    {
        _services.Dispose();
    }
}