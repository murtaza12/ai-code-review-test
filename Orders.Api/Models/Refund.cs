using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

public class Refund
{
    public int Id { get; set; }

    public int OrderId { get; set; }

    public Order Order { get; set; } = null!;

    [Precision(18, 2)]
    public decimal Amount { get; set; }

    [MaxLength(500)]
    public string Reason { get; set; } = "";

    [MaxLength(64)]
    public string ProviderReference { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}
