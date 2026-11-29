namespace Orders.Api.Payments;

public sealed record PaymentRefundResult(bool Succeeded, string? RefundReference);

public interface IPaymentGateway
{
    Task<PaymentRefundResult> RefundAsync(string paymentReference, decimal amount, CancellationToken ct = default);
}
