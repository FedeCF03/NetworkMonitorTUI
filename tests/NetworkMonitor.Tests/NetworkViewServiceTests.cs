using Microsoft.Extensions.DependencyInjection;
using NetworkMonitor.Analyzer;
using NetworkMonitor.App;
using NetworkMonitor.Core.Models;
using NetworkMonitor.Infrastructure.Data;
using NetworkMonitor.Notifications;

namespace NetworkMonitor.Tests;

public class NetworkViewServiceTests : IDisposable
{
    private readonly ServiceProvider _services;
    private readonly NetworkViewService _service;

    public NetworkViewServiceTests()
    {
        var path = Path.Combine(Path.GetTempPath(), $"test_viewservice_{Guid.NewGuid()}.db");
        var services = new ServiceCollection();
        services.AddNetworkDatabase(path);
        services.AddSingleton(new NotificationConfig());
        services.AddSingleton<Notifier>();
        services.AddSingleton<AnomalyDetector>();
        services.AddSingleton(new MonitorConfig());
        services.AddSingleton<NetworkViewService>();
        _services = services.BuildServiceProvider();
        _services.GetRequiredService<NetworkDatabase>();
        _service = _services.GetRequiredService<NetworkViewService>();
    }

    [Fact]
    public void IsCapturing_InitiallyFalse()
    {
        Assert.False(_service.IsCapturing);
    }

    [Fact]
    public void GetDevices_EmptyDb_ReturnsEmpty()
    {
        Assert.Empty(_service.GetDevices());
    }

    [Fact]
    public void MarkDeviceKnown_DeviceExists_MarksIt()
    {
        var services = _services.GetRequiredService<DeviceRepository>();
        services.Add("AA:BB:CC:DD:EE:FF", "192.168.1.1");

        var devices = _service.GetDevices();
        Assert.Single(devices);
        Assert.False(devices[0].IsKnown);

        _service.MarkDeviceKnown("AA:BB:CC:DD:EE:FF");
        Assert.True(_service.GetDevices()[0].IsKnown);
    }

    [Fact]
    public void AcknowledgeAnomaly_AnomalyExists_AcknowledgesIt()
    {
        var anomalies = _services.GetRequiredService<AnomalyRepository>();
        anomalies.Add("NEW_DEVICE", AnomalySeverity.MEDIUM, "test", "AA:BB:CC:DD:EE:FF", "10.0.0.1");

        var list = _service.GetRecentAnomalies(10);
        Assert.Single(list);
        Assert.False(list[0].Acknowledged);

        _service.AcknowledgeAnomaly(list[0].Id);
        Assert.True(_service.GetRecentAnomalies(10)[0].Acknowledged);
    }

    [Fact]
    public void GetAvailableInterfaces_ReturnsList()
    {
        var interfaces = _service.GetAvailableInterfaces();
        Assert.NotNull(interfaces);
    }

    [Fact]
    public void GetTrafficCount_EmptyDb_ReturnsZero()
    {
        Assert.Equal(0, _service.GetTrafficCount(1));
    }

    [Fact]
    public void GetAnomalyCount_EmptyDb_ReturnsZero()
    {
        Assert.Equal(0, _service.GetAnomalyCount(false));
    }

    [Fact]
    public void SelectInterface_DoesNotThrow()
    {
        _service.SelectInterface("nonexistent0");
    }

    public void Dispose()
    {
        _service.Dispose();
        _services.Dispose();
    }
}