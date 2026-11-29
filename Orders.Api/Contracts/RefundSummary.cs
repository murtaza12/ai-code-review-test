namespace Orders.Api.Contracts;

public sealed record RefundSummary(
    int Id,
    int OrderId,
    string CustomerEmail,
    decimal Amount,
    DateTimeOffset CreatedAt);
