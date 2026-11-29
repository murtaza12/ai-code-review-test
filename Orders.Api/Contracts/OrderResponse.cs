namespace Orders.Api.Contracts;

public sealed record OrderResponse(
    int Id,
    string CustomerEmail,
    decimal Total,
    decimal AmountDue,
    string Status);
