using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Tests;

public class SuspiciousPatternsTests
{
    [Fact]
    public void IsDomainSuspicious_OnionDomain_ReturnsTrue()
    {
        Assert.True(SuspiciousPatterns.IsDomainSuspicious("example.onion"));
    }

    [Fact]
    public void IsDomainSuspicious_MiningDomain_ReturnsTrue()
    {
        Assert.True(SuspiciousPatterns.IsDomainSuspicious("pool.mining.example.com"));
    }

    [Fact]
    public void IsDomainSuspicious_CryptoDomain_ReturnsTrue()
    {
        Assert.True(SuspiciousPatterns.IsDomainSuspicious("crypto-exchange.com"));
    }

    [Fact]
    public void IsDomainSuspicious_MalwareDomain_ReturnsTrue()
    {
        Assert.True(SuspiciousPatterns.IsDomainSuspicious("malware-download.net"));
    }

    [Fact]
    public void IsDomainSuspicious_BotnetDomain_ReturnsTrue()
    {
        Assert.True(SuspiciousPatterns.IsDomainSuspicious("botnet-c2.xyz"));
    }

    [Fact]
    public void IsDomainSuspicious_BitconnectDomain_ReturnsTrue()
    {
        Assert.True(SuspiciousPatterns.IsDomainSuspicious("bitconnect.io"));
    }

    [Fact]
    public void IsDomainSuspicious_NormalDomain_ReturnsFalse()
    {
        Assert.False(SuspiciousPatterns.IsDomainSuspicious("google.com"));
    }

    [Fact]
    public void IsDomainSuspicious_NormalSubdomain_ReturnsFalse()
    {
        Assert.False(SuspiciousPatterns.IsDomainSuspicious("api.github.com"));
    }

    [Fact]
    public void IsDomainSuspicious_CaseInsensitive_ReturnsTrue()
    {
        Assert.True(SuspiciousPatterns.IsDomainSuspicious("MALWARE.example.com"));
    }

    [Fact]
    public void SuspiciousPorts_ContainsKnownPorts()
    {
        Assert.Contains(4444, SuspiciousPatterns.Ports);
        Assert.Contains(1337, SuspiciousPatterns.Ports);
        Assert.Contains(31337, SuspiciousPatterns.Ports);
    }

    [Fact]
    public void SuspiciousPorts_DoesNotContainNormalPorts()
    {
        Assert.DoesNotContain(80, SuspiciousPatterns.Ports);
        Assert.DoesNotContain(443, SuspiciousPatterns.Ports);
        Assert.DoesNotContain(22, SuspiciousPatterns.Ports);
    }
}