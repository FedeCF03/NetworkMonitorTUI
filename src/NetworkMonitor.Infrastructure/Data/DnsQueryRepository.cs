using Microsoft.EntityFrameworkCore;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Infrastructure.Data;

public class DnsQueryRepository
{
    private readonly IDbContextFactory<NetworkMonitorDbContext> _factory;

    public DnsQueryRepository(IDbContextFactory<NetworkMonitorDbContext> factory)
    {
        _factory = factory;
    }

    public void Log(string srcIp, string domain, string queryType, bool isSuspicious = false)
    {
        using var context = _factory.CreateDbContext();
        context.DnsQueries.Add(new DnsQuery
        {
            Timestamp = DateTime.Now,
            SrcIp = srcIp,
            QueryDomain = domain,
            QueryType = queryType,
            IsSuspicious = isSuspicious
        });
        context.SaveChanges();
    }

    public List<string> GetDomainsByIp(string srcIp)
    {
        using var context = _factory.CreateDbContext();
        return context.DnsQueries
            .Where(d => d.SrcIp == srcIp)
            .Select(d => d.QueryDomain)
            .Distinct()
            .ToList();
    }

    public List<DnsQuery> GetRecent(int limit = 100)
    {
        using var context = _factory.CreateDbContext();
        return context.DnsQueries
            .OrderByDescending(d => d.Timestamp)
            .Take(limit)
            .ToList();
    }

    public void CleanupOlderThan(TimeSpan age)
    {
        using var context = _factory.CreateDbContext();
        var cutoff = DateTime.Now.Subtract(age);
        var old = context.DnsQueries.Where(d => d.Timestamp < cutoff);
        context.DnsQueries.RemoveRange(old);
        context.SaveChanges();
    }
}