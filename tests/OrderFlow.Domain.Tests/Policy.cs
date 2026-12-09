using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

/// <summary>The policy parameters of this variant 18 repository. ORDERFLOW_VARIANT may select another variant explicitly.</summary>
public static class Policy
{
    public static int Number =>
        int.TryParse(Environment.GetEnvironmentVariable("ORDERFLOW_VARIANT"), out var n) && n is >= 1 and <= 30 ? n : 18;

    public static QuoteRules Rules => RulesFor(Number);

    /// <summary>Variant 18 loyalty policy: one point per 25 currency units, VIP ×3, maximum 1000.</summary>
    public static LoyaltyRules Loyalty => LoyaltyFor(Number);

    public static LoyaltyRules LoyaltyFor(int n) => n == 18
        ? new LoyaltyRules { PointsStep = 25m, VipMultiplier = 3, MaxPoints = 1000 }
        : new LoyaltyRules();

    public static QuoteRules RulesFor(int n) => new()
    {
        PromoMinimum = 100m + 50m * ((n - 1) % 5),
        ParcelSize = new[] { 10, 12, 15, 20, 25, 30 }[(n - 1) % 6],
        FreeShippingThreshold = new[] { 1500m, 2000m, 2500m }[(n - 1) % 3],
    };
}
