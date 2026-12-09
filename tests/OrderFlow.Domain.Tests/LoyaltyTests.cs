using FluentAssertions;
using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class LoyaltyTests
{
    private static Quote QuoteFor(decimal net) => new(0m, 0m, net, 0, 0m, 0m, net);

    [Fact]
    public void Regular_customer_earns_one_point_per_full_variant_18_step()
        => Loyalty.PointsFor(QuoteFor(49.99m), CustomerTier.Regular, false, Policy.Loyalty).Should().Be(1);

    [Fact]
    public void Promo_benefit_disables_points_for_that_quote()
        => Loyalty.PointsFor(QuoteFor(100m), CustomerTier.Regular, true, Policy.Loyalty).Should().Be(0);

    [Fact]
    public void Vip_multiplier_is_three_for_variant_18()
        => Loyalty.PointsFor(QuoteFor(1000m), CustomerTier.VIP, false, Policy.Loyalty).Should().Be(120);

    [Fact]
    public void Variant_18_cap_is_applied_after_vip_multiplier()
    {
        var capped = Policy.LoyaltyFor(18);
        capped = new LoyaltyRules { PointsStep = capped.PointsStep, VipMultiplier = capped.VipMultiplier, MaxPoints = 100 };
        Loyalty.PointsFor(QuoteFor(1000m), CustomerTier.VIP, false, capped).Should().Be(100);
    }

    [Fact]
    public void Negative_net_is_rejected_as_caller_error()
        => new Action(() => Loyalty.PointsFor(QuoteFor(-1m), CustomerTier.Regular, false, Policy.Loyalty))
            .Should().Throw<ArgumentOutOfRangeException>();

    [Theory]
    [InlineData(0)] [InlineData(-1)]
    public void Points_step_must_be_positive(decimal step)
    {
        var variant = Policy.Loyalty;
        var invalid = new LoyaltyRules { PointsStep = step, VipMultiplier = variant.VipMultiplier, MaxPoints = variant.MaxPoints };
        new Action(() => Loyalty.PointsFor(QuoteFor(25m), CustomerTier.Regular, false, invalid))
            .Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Loyalty_cap_and_multiplier_must_be_valid()
    {
        var variant = Policy.Loyalty;
        var invalidCap = new LoyaltyRules { PointsStep = variant.PointsStep, VipMultiplier = variant.VipMultiplier, MaxPoints = -1 };
        new Action(() => Loyalty.PointsFor(QuoteFor(25m), CustomerTier.Regular, false, invalidCap))
            .Should().Throw<ArgumentOutOfRangeException>();
        var invalidMultiplier = new LoyaltyRules { PointsStep = variant.PointsStep, VipMultiplier = 0, MaxPoints = variant.MaxPoints };
        new Action(() => Loyalty.PointsFor(QuoteFor(25m), CustomerTier.Regular, false, invalidMultiplier))
            .Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Extremely_large_vip_quote_is_saturated_at_the_variant_cap()
        => Loyalty.PointsFor(QuoteFor(1_000_000_000_000m), CustomerTier.VIP, false, Policy.Loyalty).Should().Be(1000);

    [Fact]
    public void Zero_net_earns_zero_points()
        => Loyalty.PointsFor(QuoteFor(0m), CustomerTier.Regular, false, Policy.Loyalty).Should().Be(0);
}

