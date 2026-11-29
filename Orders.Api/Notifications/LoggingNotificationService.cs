namespace Orders.Api.Notifications;

/// <summary>Stand-in until the email provider is wired up.</summary>
public sealed class LoggingNotificationService(ILogger<LoggingNotificationService> logger) : INotificationService
{
    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        logger.LogInformation("Notification queued: {Subject}", subject);
        return Task.CompletedTask;
    }
}
