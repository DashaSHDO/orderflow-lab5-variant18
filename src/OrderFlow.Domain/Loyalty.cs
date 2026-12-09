namespace OrderFlow.Domain;

public sealed class LoyaltyRules
{
    public decimal PointsStep { get; init; } = 10m;
    public int VipMultiplier { get; init; } = 2;
    public int MaxPoints { get; init; } = 500;
}

public static class Loyalty
{
    public static int PointsFor(Quote quote, CustomerTier tier, bool promoApplied, LoyaltyRules rules)
    {
        ArgumentNullException.ThrowIfNull(rules);
        if (quote.Net < 0m) throw new ArgumentOutOfRangeException(nameof(quote), "Quote net cannot be negative.");
        if (rules.PointsStep <= 0m) throw new ArgumentOutOfRangeException(nameof(rules), "PointsStep must be positive.");
        if (rules.VipMultiplier < 1 || rules.MaxPoints < 0) throw new ArgumentOutOfRangeException(nameof(rules));
        if (promoApplied) return 0;
        var points = decimal.ToInt32(decimal.Floor(quote.Net / rules.PointsStep))
            * (tier == CustomerTier.VIP ? rules.VipMultiplier : 1);
        return Math.Min(points, rules.MaxPoints);
    }
}
