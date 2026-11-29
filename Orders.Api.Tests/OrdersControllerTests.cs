using Microsoft.AspNetCore.Mvc;
using Orders.Api.Contracts;
using Orders.Api.Controllers;
using Orders.Api.Services;

namespace Orders.Api.Tests;

public class OrdersControllerTests
{
    [Fact]
    public async Task Get_returns_not_found_for_unknown_order()
    {
        using var db = TestDb.Create();
        var controller = new OrdersController(new OrderService(db, new RecordingNotificationService()));

        var result = await controller.Get(7, CancellationToken.None);

        Assert.IsType<NotFoundResult>(result.Result);
    }

    [Fact]
    public async Task Create_returns_created_with_location_of_new_order()
    {
        using var db = TestDb.Create();
        var controller = new OrdersController(new OrderService(db, new RecordingNotificationService()));

        var result = await controller.Create(
            new CreateOrderRequest { CustomerEmail = "li@example.com", PaymentReference = "pay_9", Total = 80m },
            CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(result.Result);
        var body = Assert.IsType<OrderResponse>(created.Value);
        Assert.Equal(nameof(OrdersController.Get), created.ActionName);
        Assert.Equal(body.Id, created.RouteValues!["id"]);
        Assert.Equal(80m, body.AmountDue);
    }
}
