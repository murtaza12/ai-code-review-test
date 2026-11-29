using Microsoft.EntityFrameworkCore;
using Orders.Api.Notifications;
using Orders.Api.Payments;

namespace Orders.Api.Tests;

internal static class TestDb
{
    public static AppDbContext Create() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
}

internal sealed class RecordingNotificationService : INotificationService
{
    public List<(string To, string Subject)> Sent { get; } = [];

    public Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        Sent.Add((to, subject));
        return Task.CompletedTask;
    }
}

internal sealed class StubPaymentGateway(bool succeed = true) : IPaymentGateway
{
    public List<(string PaymentReference, decimal Amount)> Calls { get; } = [];

    public Task<PaymentRefundResult> RefundAsync(string paymentReference, decimal amount, CancellationToken ct = default)
    {
        Calls.Add((paymentReference, amount));
        return Task.FromResult(new PaymentRefundResult(succeed, succeed ? $"re_{Calls.Count}" : null));
    }
}
