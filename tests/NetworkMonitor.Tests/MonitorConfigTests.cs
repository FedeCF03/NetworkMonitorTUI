using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Tests;

public class MonitorConfigTests
{
    [Fact]
    public void Load_NonExistentFile_ReturnsDefaults()
    {
        var config = MonitorConfig.Load("/tmp/nonexistent_test_config.json");
        Assert.Equal("network_monitor.db", config.DbPath);
        Assert.Null(config.CaptureInterface);
        Assert.Equal(30, config.DetectionIntervalSeconds);
        Assert.Equal(2, config.RefreshIntervalSeconds);
    }

    [Fact]
    public void Load_ValidJson_ReturnsConfig()
    {
        var path = Path.GetTempFileName();
        try
        {
            var json = """{"DbPath": "test.db", "DetectionIntervalSeconds": 60, "RefreshIntervalSeconds": 5}""";
            File.WriteAllText(path, json);

            var config = MonitorConfig.Load(path);
            Assert.Equal("test.db", config.DbPath);
            Assert.Equal(60, config.DetectionIntervalSeconds);
            Assert.Equal(5, config.RefreshIntervalSeconds);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void ApplyEnvironmentOverrides_OverridesConfig()
    {
        var config = new MonitorConfig();
        try
        {
            Environment.SetEnvironmentVariable("NTFY_TOPIC", "test-topic");
            Environment.SetEnvironmentVariable("CAPTURE_INTERFACE", "eth0");

            config.ApplyEnvironmentOverrides();

            Assert.Equal("test-topic", config.Notifications.NtfyTopic);
            Assert.Equal("eth0", config.CaptureInterface);
        }
        finally
        {
            Environment.SetEnvironmentVariable("NTFY_TOPIC", null);
            Environment.SetEnvironmentVariable("CAPTURE_INTERFACE", null);
        }
    }

    [Fact]
    public void Defaults_HaveCorrectValues()
    {
        var config = new MonitorConfig();
        Assert.Equal(7, config.TrafficRetentionDays);
        Assert.Equal(7, config.DnsRetentionDays);
        Assert.Equal(30, config.AcknowledgedAnomalyRetentionDays);
        Assert.Equal(1, config.CleanupIntervalHours);
    }
}