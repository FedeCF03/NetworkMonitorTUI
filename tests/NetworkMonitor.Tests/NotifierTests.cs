using NetworkMonitor.Notifications;

namespace NetworkMonitor.Tests;

public class NotifierTests
{
    [Fact]
    public void Notifier_CreatedWithDefaultConfig_DoesNotThrow()
    {
        var notifier = new Notifier();
        Assert.NotNull(notifier);
        notifier.Dispose();
    }

    [Fact]
    public void Notifier_CreatedWithCustomConfig_DoesNotThrow()
    {
        var config = new NotificationConfig
        {
            NtfyTopic = "test-topic",
            TelegramBotToken = null,
            TelegramChatId = null
        };
        var notifier = new Notifier(config);
        Assert.NotNull(notifier);
        notifier.Dispose();
    }
}