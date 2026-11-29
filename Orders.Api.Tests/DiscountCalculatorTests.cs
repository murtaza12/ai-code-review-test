using Orders.Api.Pricing;

namespace Orders.Api.Tests;

public class DiscountCalculatorTests
{
    [Theory]
    [InlineData(50, 50)]
    [InlineData(100, 100)]
    [InlineData(200, 190)]
    [InlineData(500, 475)]
    [InlineData(1000, 900)]
    [InlineData(123.45, 117.28)]
    public void AmountDue_applies_volume_discount(decimal total, decimal expected)
    {
        Assert.Equal(expected, DiscountCalculator.AmountDue(total));
    }
}
