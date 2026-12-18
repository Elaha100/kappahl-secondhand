using Kappahl.Application.Services;
using Xunit;

namespace Kappahl.UnitTests;

public class PriceCalculatorTests
{
    [Theory]
    [InlineData(80, 100, 80)]
    [InlineData(120, 70, 84)]
    [InlineData(150, 40, 60)]
    [InlineData(300, 70, 210)]
    [InlineData(60, 40, 24)]
    [InlineData(5, 70, 4)]
    public void CalculatesCorrectPrice(
        int basePrice, int factorPercent, int expected)
    {
        Assert.Equal(
            (decimal)expected,
            PriceCalculator.Calculate(basePrice, factorPercent / 100m));
    }

    [Theory]
    [InlineData(68, true)]
    [InlineData(84, true)]
    [InlineData(100, true)]
    [InlineData(67, false)]
    [InlineData(101, false)]
    public void AdjustmentUsesOriginalPrice(int newPrice, bool expected)
    {
        Assert.Equal(
            expected,
            PriceCalculator.IsAdjustmentAllowed(84m, newPrice));
    }
}
