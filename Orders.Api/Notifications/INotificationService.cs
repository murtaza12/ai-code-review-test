namespace Orders.Api.Notifications;

public interface INotificationService
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);
}
