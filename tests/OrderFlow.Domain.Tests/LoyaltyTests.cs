using FluentAssertions;
using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class LoyaltyTests
{
    private static Quote QuoteFor(decimal net) => new(0m, 0m, net, 0, 0m, 0m, net);

    [Fact]
    public void Regular_customer_earns_one_point_per_full_default_step()
    {
        var quote = QuoteFor(19.99m);
        int points = Loyalty.PointsFor(quote, CustomerTier.Regular, false, new LoyaltyRules());
        points.Should().Be(1);
    }

    [Fact]
    public void Promo_benefit_disables_points_for_that_quote()
    {
        Loyalty.PointsFor(QuoteFor(100m), CustomerTier.Regular, true, new LoyaltyRules()).Should().Be(0);
    }

    [Fact]
    public void Vip_multiplier_applies_to_regular_points()
    {
        Loyalty.PointsFor(QuoteFor(100m), CustomerTier.VIP, false, new LoyaltyRules()).Should().Be(20);
    }

    [Fact]
    public void Maximum_points_are_capped_after_multiplier()
    {
        Loyalty.PointsFor(QuoteFor(5000m), CustomerTier.VIP, false, new LoyaltyRules { MaxPoints = 500 })
            .Should().Be(500);
    }

    [Fact]
    public void Negative_net_is_rejected_as_caller_error()
    {
        var negative = QuoteFor(-1m);
        var act = () => Loyalty.PointsFor(negative, CustomerTier.Regular, false, new LoyaltyRules());
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)]
    public void Points_step_must_be_positive(decimal step)
    {
        var act = () => Loyalty.PointsFor(QuoteFor(25m), CustomerTier.Regular, false, new LoyaltyRules { PointsStep = step });
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Loyalty_cap_and_multiplier_must_be_valid()
    {
        var invalidCap = () => Loyalty.PointsFor(QuoteFor(25m), CustomerTier.Regular, false, new LoyaltyRules { MaxPoints = -1 });
        invalidCap.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Variant_18_uses_step_25_multiplier_3_and_cap_1000()
    {
        var variant18 = new LoyaltyRules { PointsStep = 25m, VipMultiplier = 3, MaxPoints = 1000 };
        Loyalty.PointsFor(QuoteFor(49.99m), CustomerTier.Regular, false, variant18).Should().Be(1);
        Loyalty.PointsFor(QuoteFor(1000m), CustomerTier.VIP, false, variant18).Should().Be(120);
        Loyalty.PointsFor(QuoteFor(1000m), CustomerTier.VIP, true, variant18).Should().Be(0);
        Loyalty.PointsFor(QuoteFor(0m), CustomerTier.Regular, false, variant18).Should().Be(0);
        var cappedVariant18 = new LoyaltyRules { PointsStep = 25m, VipMultiplier = 3, MaxPoints = 100 };
        Loyalty.PointsFor(QuoteFor(1000m), CustomerTier.VIP, false, cappedVariant18).Should().Be(100);
    }
}
