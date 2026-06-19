using NetworkMonitor.Core.Models;
using System.Text;
using System.Text.Json;

namespace NetworkMonitor.Notifications;

public class NotificationConfig
{
    public string? NtfyTopic { get; set; } = "network-monitor-alerts";
    public string? TelegramBotToken { get; set; }
    public string? TelegramChatId { get; set; }
}

public class Notifier : IDisposable
{
    private readonly NotificationConfig _config;
    private readonly HttpClient _httpClient;

    public Notifier(NotificationConfig? config = null)
    {
        _config = config ?? new NotificationConfig();
        _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
    }

    public async Task SendNotificationAsync(Anomaly anomaly)
    {
        var severityEmoji = anomaly.Severity switch
        {
            AnomalySeverity.LOW => "🟡",
            AnomalySeverity.MEDIUM => "🟠",
            AnomalySeverity.HIGH => "🔴",
            AnomalySeverity.CRITICAL => "🚨",
            _ => "⚠️"
        };

        var message = $"""
            {severityEmoji} ALERTA DE RED - {anomaly.Severity}

            Tipo: {anomaly.AnomalyType}
            Descripción: {anomaly.Description}
            Dispositivo: {anomaly.DeviceMac ?? "N/A"}
            IP: {anomaly.DeviceIp ?? "N/A"}
            Detalles: {anomaly.Details ?? "N/A"}
            Hora: {anomaly.Timestamp:yyyy-MM-dd HH:mm:ss}
            """;

        var tasks = new List<Task>();

        if (!string.IsNullOrEmpty(_config.NtfyTopic))
            tasks.Add(SendNtfyAsync(message, anomaly.Severity));

        if (!string.IsNullOrEmpty(_config.TelegramBotToken) && !string.IsNullOrEmpty(_config.TelegramChatId))
            tasks.Add(SendTelegramAsync(message));

        await Task.WhenAll(tasks);
    }

    private async Task SendNtfyAsync(string message, AnomalySeverity severity)
    {
        try
        {
            var priority = severity switch
            {
                AnomalySeverity.LOW => 2,
                AnomalySeverity.MEDIUM => 3,
                AnomalySeverity.HIGH => 4,
                AnomalySeverity.CRITICAL => 5,
                _ => 3
            };

            var request = new HttpRequestMessage(HttpMethod.Post, $"https://ntfy.sh/{_config.NtfyTopic}")
            {
                Content = new StringContent(message, Encoding.UTF8, "text/plain")
            };
            request.Headers.Add("Title", $"Alerta de Red - {severity}");
            request.Headers.Add("Priority", priority.ToString());
            request.Headers.Add("Tags", "warning,computer");

            var response = await _httpClient.SendAsync(request);

            if (response.IsSuccessStatusCode)
                Console.WriteLine($"[+] Notificación enviada a ntfy.sh/{_config.NtfyTopic}");
            else
                Console.WriteLine($"[!] Error enviando a ntfy: {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Error en notificación ntfy: {ex.Message}");
        }
    }

    private async Task SendTelegramAsync(string message)
    {
        try
        {
            var url = $"https://api.telegram.org/bot{_config.TelegramBotToken}/sendMessage";
            var payload = new
            {
                chat_id = _config.TelegramChatId,
                text = message,
                parse_mode = "HTML"
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(url, content);

            if (response.IsSuccessStatusCode)
                Console.WriteLine("[+] Notificación enviada a Telegram");
            else
                Console.WriteLine($"[!] Error enviando a Telegram: {(int)response.StatusCode}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[!] Error en notificación Telegram: {ex.Message}");
        }
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
