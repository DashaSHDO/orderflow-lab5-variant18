using System.Reflection;
using System.Runtime.CompilerServices;
using OrderFlow.Domain;

namespace OrderFlow.Quote.SuiteA;

// Suite A over the quote engine. Written by a colleague who wanted to "test every helper, including the private
// ones, so that nothing can change unnoticed". Every test is green on release 1.4 as shipped.

public class SuiteA_StructuralTests
{
    private static readonly QuoteRules Rules = new();

    private static MethodInfo Private(string name) =>
        typeof(Quoting).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new MissingMethodException(nameof(Quoting), name);

    [Fact]
    public void A_trimmed_case_insensitive_code_applies_the_public_promo_rule()
    {
        var lines = new List<OrderLine> { new() { ProductName = "Notebook", UnitPrice = 250m, Quantity = 1 } };
        var quote = Quoting.Calculate(lines, CustomerTier.Regular, " welcome ", true, Rules);

        quote.Discount.Should().Be(12.50m, "a trimmed, case-insensitive first-order code earns five percent");
    }

    [Fact]
    public void The_private_bonus_helper_gives_a_VIP_5_points()
    {
        decimal bonus = (decimal)Private("BonusFor").Invoke(null, [CustomerTier.VIP, Rules])!;

        bonus.Should().Be(0.05m);
    }

    [Fact]
    public void The_private_rounding_helper_rounds_half_a_cent_away_from_zero()
    {
        decimal rounded = Quoting.Round(100.005m);

        rounded.Should().Be(100.01m);
    }

    [Fact]
    public void Parcels_are_computed_with_the_add_parcel_size_minus_one_formula()
    {
        string source = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ThisFile())!, "..", "..", "src", "OrderFlow.Domain", "Quoting.cs"));

        source.Should().Contain("return (totalQuantity + r.ParcelSize - 1) / r.ParcelSize;");
    }

    [Fact]
    public void The_message_for_a_quantity_out_of_range_is_exactly_as_written()
    {
        var lines = new List<OrderLine> { new() { ProductName = "Stapler", UnitPrice = 12.90m, Quantity = 0 } };

        Action act = () => Quoting.Calculate(lines, CustomerTier.Regular, null, isFirstOrder: false, Rules);

        act.Should().Throw<DomainException>().WithMessage("The quantity of Stapler must be between 1 and 100.");
    }

    [Fact]
    public void A_quote_prints_its_seven_amounts_in_order()
    {
        var lines = new List<OrderLine>
        {
            new() { ProductName = "Standing desk", UnitPrice = 499.00m, Quantity = 2 },
            new() { ProductName = "Office chair", UnitPrice = 189.00m, Quantity = 1 },
            new() { ProductName = "Stapler", UnitPrice = 12.90m, Quantity = 1 },
            new() { ProductName = "Paper clip", UnitPrice = 0.10m, Quantity = 1 },
        };

        OrderFlow.Domain.Quote quote = Quoting.Calculate(lines, CustomerTier.Regular, "WELCOME", isFirstOrder: true, Rules);

        quote.Subtotal.Should().Be(1200m);
        quote.Discount.Should().Be(180m);
        quote.Net.Should().Be(1020m);
        quote.Parcels.Should().Be(1);
        quote.Shipping.Should().Be(50m);
        quote.Vat.Should().Be(214m);
        quote.Total.Should().Be(1284m);
    }

    private static string ThisFile([CallerFilePath] string path = "") => path;
}
