using System.ComponentModel.DataAnnotations;

namespace Orders.Api.Contracts
{
    public sealed class CreateOrderRequest
    {
        [Required, EmailAddress, MaxLength(256)]
        public string CustomerEmail { get; init; } = "";

        [Required, MaxLength(64)]
        public string PaymentReference { get; init; } = "";

        [Range(typeof(decimal), "0.01", "1000000")]
        public decimal Total { get; init; }
    }
}
