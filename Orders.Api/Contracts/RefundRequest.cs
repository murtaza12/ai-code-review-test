using System.ComponentModel.DataAnnotations;

namespace Orders.Api.Contracts;

public sealed class RefundRequest
{
    public decimal Amount { get; init; }

    [MaxLength(500)]
    public string Reason { get; init; } = "";
}
