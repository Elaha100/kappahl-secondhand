namespace Kappahl.Application.Services;

public static class PriceCalculator
{
    public static decimal Calculate(decimal basePrice, decimal factor)
    {
        if (basePrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(basePrice));

        if (factor <= 0 || factor > 1)
            throw new ArgumentOutOfRangeException(nameof(factor));

        return Math.Round(
            basePrice * factor,
            0,
            MidpointRounding.AwayFromZero);
    }

    public static decimal Minimum(decimal originalPrice)
        => Math.Ceiling(originalPrice * 0.80m);

    public static decimal Maximum(decimal originalPrice)
        => Math.Floor(originalPrice * 1.20m);

    public static bool IsAdjustmentAllowed(
        decimal originalPrice, decimal newPrice)
    {
        return originalPrice > 0
            && newPrice == Math.Truncate(newPrice)
            && newPrice >= Minimum(originalPrice)
            && newPrice <= Maximum(originalPrice);
    }
}
