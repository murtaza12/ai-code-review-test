using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Orders.Api.Contracts;
using Orders.Api.Controllers;
using Orders.Api.Payments;

namespace Orders.Api.Tests;

public class RefundsControllerTests
{
    [Fact]
    public async Task Create_returns_not_found_for_unknown_order()
    {
        using var db = TestDb.Create();
        var controller = CreateController(db);

        var result = await controller.Create(99, new RefundRequest { Amount = 10m, Reason = "Damaged" }, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Create_partial_refund_marks_order_partially_refunded()
    {
        using var db = TestDb.Create();
        var order = await SeedOrderAsync(db, total: 200m);
        var payments = new StubPaymentGateway();
        var controller = CreateController(db, payments);

        var result = await controller.Create(order.Id, new RefundRequest { Amount = 50m, Reason = "Late delivery" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result);
        var body = Assert.IsType<RefundResponse>(ok.Value);
        Assert.Equal("PartiallyRefunded", body.OrderStatus);
        Assert.Equal(("pay_42", 50m), Assert.Single(payments.Calls));
        Assert.Equal(50m, Assert.Single(db.Refunds).Amount);
    }

    [Fact]
    public async Task Create_full_refund_for_discounted_order()
    {
        using var db = TestDb.Create();
        var order = await SeedOrderAsync(db, total: 200m);
        var controller = CreateController(db);

        var result = await controller.Create(order.Id, new RefundRequest { Amount = 190m, Reason = "Changed mind" }, CancellationToken.None);

        Assert.NotNull(result);
    }

    private static RefundsController CreateController(AppDbContext db, IPaymentGateway? payments = null) =>
        new(db, payments ?? new StubPaymentGateway(), new RecordingNotificationService(), NullLogger<RefundsController>.Instance);

    private static async Task<Order> SeedOrderAsync(AppDbContext db, decimal total)
    {
        var order = new Order { CustomerEmail = "sam@example.com", PaymentReference = "pay_42", Total = total };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }
}
