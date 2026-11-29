using Microsoft.EntityFrameworkCore;
using Orders.Api.Contracts;
using Orders.Api.Notifications;
using Orders.Api.Pricing;

namespace Orders.Api.Services;

public interface IOrderService
{
    Task<OrderResponse?> GetAsync(int id, CancellationToken ct = default);

    Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken ct = default);
}

public sealed class OrderService(AppDbContext db, INotificationService notifications) : IOrderService
{
    public async Task<OrderResponse?> GetAsync(int id, CancellationToken ct = default)
    {
        var order = await db.Orders.AsNoTracking().FirstOrDefaultAsync(o => o.Id == id, ct);
        return order is null ? null : ToResponse(order);
    }

    public async Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken ct = default)
    {
        var order = new Order
        {
            CustomerEmail = request.CustomerEmail,
            PaymentReference = request.PaymentReference,
            Total = request.Total,
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        await notifications.SendAsync(
            order.CustomerEmail,
            "Order received",
            $"Thanks! Order #{order.Id} is confirmed.",
            ct);

        return ToResponse(order);
    }

    private static OrderResponse ToResponse(Order order) =>
        new(order.Id, order.CustomerEmail, order.Total, DiscountCalculator.AmountDue(order.Total), order.Status);
}
