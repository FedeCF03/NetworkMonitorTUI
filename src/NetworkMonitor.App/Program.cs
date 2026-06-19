using Microsoft.Extensions.DependencyInjection;
using NetworkMonitor.Analyzer;
using NetworkMonitor.App;
using NetworkMonitor.Core.Models;
using NetworkMonitor.Infrastructure.Data;
using NetworkMonitor.Notifications;
using NetworkMonitor.Presentation;

namespace NetworkMonitor.App;

static class Program
{
    static void Main(string[] args)
    {
        var configPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        var config = MonitorConfig.Load(configPath);
        config.ApplyEnvironmentOverrides();

        var services = new ServiceCollection();
        var dbPath = Path.Combine(AppContext.BaseDirectory, config.DbPath);
        services.AddNetworkDatabase(dbPath);

        services.AddSingleton<NotificationConfig>(sp => new NotificationConfig
        {
            NtfyTopic = config.Notifications.NtfyTopic,
            TelegramBotToken = config.Notifications.TelegramBotToken,
            TelegramChatId = config.Notifications.TelegramChatId
        });
        services.AddSingleton<Notifier>(sp => new Notifier(sp.GetRequiredService<NotificationConfig>()));
        services.AddSingleton<MonitorConfig>(config);
        services.AddSingleton<AnomalyDetector>();
        services.AddSingleton<INetworkViewService, NetworkViewService>();
        services.AddSingleton<TuiApplication>();

        var sp = services.BuildServiceProvider();
        sp.GetRequiredService<NetworkDatabase>();
        var tui = sp.GetRequiredService<TuiApplication>();
        tui.Run();
    }
}
