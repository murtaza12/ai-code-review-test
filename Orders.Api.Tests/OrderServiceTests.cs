using Orders.Api.Contracts;
using Orders.Api.Services;

namespace Orders.Api.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateAsync_saves_order_and_sends_confirmation()
    {
        using var db = TestDb.Create();
        var notifications = new RecordingNotificationService();
        var service = new OrderService(db, notifications);

        var response = await service.CreateAsync(new CreateOrderRequest
        {
            CustomerEmail = "ana@example.com",
            PaymentReference = "pay_123",
            Total = 200m,
        });

        var saved = Assert.Single(db.Orders);
        Assert.Equal(saved.Id, response.Id);
        Assert.Equal(190m, response.AmountDue);
        Assert.Equal("New", response.Status);
        Assert.Equal(("ana@example.com", "Order received"), Assert.Single(notifications.Sent));
    }

    [Fact]
    public async Task GetAsync_returns_null_for_unknown_order()
    {
        using var db = TestDb.Create();
        var service = new OrderService(db, new RecordingNotificationService());

        Assert.Null(await service.GetAsync(42));
    }
}
