namespace Orders.Api.Contracts;

public sealed record RefundResponse(int Id, int OrderId, decimal Amount, string OrderStatus);
