namespace NetworkMonitor.Core.Models;

public class MonitorConfigNotification
{
    public string NtfyTopic { get; set; } = "network-monitor-alerts";
    public string? TelegramBotToken { get; set; }
    public string? TelegramChatId { get; set; }
}

public class MonitorConfig
{
    public string DbPath { get; set; } = "network_monitor.db";
    public string? CaptureInterface { get; set; }
    public int DetectionIntervalSeconds { get; set; } = 30;
    public int CleanupIntervalHours { get; set; } = 1;
    public int TrafficRetentionDays { get; set; } = 7;
    public int DnsRetentionDays { get; set; } = 7;
    public int AcknowledgedAnomalyRetentionDays { get; set; } = 30;
    public int RefreshIntervalSeconds { get; set; } = 2;

    public MonitorConfigNotification Notifications { get; set; } = new();

    public static MonitorConfig Load(string path)
    {
        if (!File.Exists(path))
            return new MonitorConfig();

        try
        {
            var json = File.ReadAllText(path);
            return System.Text.Json.JsonSerializer.Deserialize<MonitorConfig>(json,
                new System.Text.Json.JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? new MonitorConfig();
        }
        catch
        {
            Console.WriteLine($"[!] Error leyendo configuración desde {path}, usando valores por defecto");
            return new MonitorConfig();
        }
    }

    public void ApplyEnvironmentOverrides()
    {
        var ntfyTopic = Environment.GetEnvironmentVariable("NTFY_TOPIC");
        if (ntfyTopic != null) Notifications.NtfyTopic = ntfyTopic;

        var telegramToken = Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN");
        if (telegramToken != null) Notifications.TelegramBotToken = telegramToken;

        var telegramChatId = Environment.GetEnvironmentVariable("TELEGRAM_CHAT_ID");
        if (telegramChatId != null) Notifications.TelegramChatId = telegramChatId;

        var captureIface = Environment.GetEnvironmentVariable("CAPTURE_INTERFACE");
        if (captureIface != null) CaptureInterface = captureIface;
    }
}