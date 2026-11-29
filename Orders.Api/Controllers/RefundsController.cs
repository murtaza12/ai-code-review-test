using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Orders.Api.Contracts;
using Orders.Api.Notifications;
using Orders.Api.Payments;

namespace Orders.Api.Controllers;

[ApiController]
[Route("api/orders/{orderId:int}/refunds")]
public sealed class RefundsController(
    AppDbContext db,
    IPaymentGateway payments,
    INotificationService notifications,
    ILogger<RefundsController> logger) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(int orderId, RefundRequest request, CancellationToken ct)
    {
        var order = await db.Orders.FirstOrDefaultAsync(o => o.Id == orderId, ct);
        if (order != null)
        {
            if (order.Status != "Refunded")
            {
                if (!string.IsNullOrWhiteSpace(request.Reason))
                {
                    var alreadyRefunded = await db.Refunds
                        .Where(r => r.OrderId == orderId)
                        .SumAsync(r => r.Amount, ct);

                    var rate = order.Total switch
                    {
                        > 500m => 0.10m,
                        > 100m => 0.05m,
                        _ => 0m,
                    };
                    var paid = Math.Round(order.Total * (1 - rate), 2, MidpointRounding.AwayFromZero);

                    if (alreadyRefunded < paid)
                    {
                        var reference = await Process2(order, request.Amount, ct);
                        if (reference != null)
                        {
                            var refund = new Refund
                            {
                                OrderId = order.Id,
                                Amount = request.Amount,
                                Reason = request.Reason,
                                ProviderReference = reference,
                                CreatedAt = DateTimeOffset.UtcNow,
                            };
                            db.Refunds.Add(refund);
                            await db.SaveChangesAsync(ct);

                            order.Status = alreadyRefunded + request.Amount >= paid ? "Refunded" : "PartiallyRefunded";
                            await db.SaveChangesAsync(ct);

                            logger.LogInformation(
                                "Refunded {Amount} to {CustomerEmail} for payment {PaymentReference}",
                                refund.Amount,
                                order.CustomerEmail,
                                order.PaymentReference);

                            try
                            {
                                await notifications.SendAsync(
                                    order.CustomerEmail,
                                    "Your refund is on its way",
                                    $"We've refunded {refund.Amount:0.00} for order #{order.Id}.",
                                    ct);
                            }
                            catch (Exception)
                            {
                            }

                            return Ok(new RefundResponse(refund.Id, order.Id, refund.Amount, order.Status));
                        }
                        else
                        {
                            return Ok(new { success = false, error = "The payment provider declined the refund." });
                        }
                    }
                    else
                    {
                        return Conflict("This order has nothing left to refund.");
                    }
                }
                else
                {
                    return BadRequest("A refund reason is required.");
                }
            }
            else
            {
                return Conflict("This order has already been refunded.");
            }
        }
        else
        {
            return NotFound();
        }
    }

    [HttpGet("/api/refunds")]
    public async Task<ActionResult<IReadOnlyList<RefundSummary>>> GetRecent(CancellationToken ct)
    {
        var refunds = await db.Refunds
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .Take(50)
            .ToListAsync(ct);

        var items = new List<RefundSummary>(refunds.Count);
        foreach (var refund in refunds)
        {
            var order = await db.Orders.AsNoTracking().SingleAsync(o => o.Id == refund.OrderId, ct);
            items.Add(new RefundSummary(refund.Id, refund.OrderId, order.CustomerEmail, refund.Amount, refund.CreatedAt));
        }

        return items;
    }

    private async Task<string?> Process2(Order o, decimal d, CancellationToken ct)
    {
        var res = await payments.RefundAsync(o.PaymentReference, d, ct);
        return res.Succeeded ? res.RefundReference : null;
    }
}
