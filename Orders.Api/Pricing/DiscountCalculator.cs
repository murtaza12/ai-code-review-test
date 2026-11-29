namespace Orders.Api.Pricing;

public static class DiscountCalculator
{
    /// <summary>Volume discount: 10% over 500, 5% over 100, rounded to cents.</summary>
    public static decimal AmountDue(decimal total)
    {
        var rate = total switch
        {
            > 500m => 0.10m,
            > 100m => 0.05m,
            _ => 0m,
        };

        return Math.Round(total * (1 - rate), 2, MidpointRounding.AwayFromZero);
    }
}
