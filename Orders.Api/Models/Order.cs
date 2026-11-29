using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

public class Order
{
    public int Id { get; set; }

    [MaxLength(256)]
    public string CustomerEmail { get; set; } = "";

    [MaxLength(64)]
    public string PaymentReference { get; set; } = "";

    [Precision(18, 2)]
    public decimal Total { get; set; }

    public string Status { get; set; } = "New";
}
