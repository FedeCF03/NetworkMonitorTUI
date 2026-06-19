using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetworkMonitor.Core.Models;

namespace NetworkMonitor.Infrastructure.Data;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddNetworkDatabase(this IServiceCollection services, string dbPath)
    {
        services.AddDbContextFactory<NetworkMonitorDbContext>(options =>
            options.UseSqlite($"Data Source={dbPath}"));

        services.AddSingleton<DeviceRepository>();
        services.AddSingleton<TrafficLogRepository>();
        services.AddSingleton<DnsQueryRepository>();
        services.AddSingleton<AnomalyRepository>();
        services.AddSingleton<NetworkDatabase>();

        return services;
    }
}