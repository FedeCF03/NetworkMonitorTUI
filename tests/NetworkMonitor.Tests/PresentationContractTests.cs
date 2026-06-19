using NetworkMonitor.Core.Models;
using NetworkMonitor.Presentation;

namespace NetworkMonitor.Tests;

public class PresentationContractTests
{
    [Fact]
    public void InterfaceInfo_StoresNameAndDescription()
    {
        var info = new InterfaceInfo("eth0", "Ethernet adapter");
        Assert.Equal("eth0", info.Name);
        Assert.Equal("Ethernet adapter", info.Description);
    }

    [Fact]
    public void INetworkViewService_ExposesExpectedMembers()
    {
        var type = typeof(INetworkViewService);
        Assert.NotNull(type.GetProperty(nameof(INetworkViewService.IsCapturing)));

        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.StartCapture)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.StopCapture)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.GetAvailableInterfaces)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.SelectInterface)));

        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.GetDevices)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.GetRecentAnomalies)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.GetRecentTraffic)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.GetRecentDnsQueries)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.GetTrafficCount)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.GetAnomalyCount)));

        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.MarkDeviceKnown)));
        Assert.NotNull(type.GetMethod(nameof(INetworkViewService.AcknowledgeAnomaly)));
    }

    [Fact]
    public void TuiApplication_CanBeConstructedWithServiceAndConfig()
    {
        var fakeService = new FakeNetworkViewService();
        var config = new MonitorConfig();
        var tui = new TuiApplication(fakeService, config);
        Assert.NotNull(tui);
    }

    private class FakeNetworkViewService : INetworkViewService
    {
        public bool IsCapturing => false;
        public void StartCapture() { }
        public void StopCapture() { }
        public IReadOnlyList<InterfaceInfo> GetAvailableInterfaces() => Array.Empty<InterfaceInfo>();
        public void SelectInterface(string interfaceName) { }
        public IReadOnlyList<Device> GetDevices() => Array.Empty<Device>();
        public IReadOnlyList<Anomaly> GetRecentAnomalies(int limit) => Array.Empty<Anomaly>();
        public IReadOnlyList<TrafficLog> GetRecentTraffic(int limit) => Array.Empty<TrafficLog>();
        public IReadOnlyList<DnsQuery> GetRecentDnsQueries(int limit) => Array.Empty<DnsQuery>();
        public int GetTrafficCount(int lastHours) => 0;
        public int GetAnomalyCount(bool unacknowledgedOnly) => 0;
        public void MarkDeviceKnown(string mac) { }
        public void AcknowledgeAnomaly(int id) { }
    }
}