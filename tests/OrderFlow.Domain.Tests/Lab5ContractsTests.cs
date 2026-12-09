using FluentAssertions;
using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class Lab5ContractsTests
{
    private static Product Product(int id = 1, decimal price = 12.90m) => new() { Id = id, Name = "Stapler", Price = price };

    [Fact]
    public void Basket_add_and_change_preserve_invariants_and_subtotal()
    {
        var basket = new Basket();
        basket.Add(Product(), 2);
        basket.ChangeQuantity(1, 3);
        basket.ItemCount.Should().Be(3);
        basket.Subtotal.Should().Be(38.70m);
    }

    [Theory]
    [InlineData(0)] [InlineData(101)]
    public void Basket_rejects_quantity_outside_inclusive_contract(int quantity)
        => new Action(() => new Basket().Add(Product(), quantity)).Should().Throw<DomainException>();

    [Fact]
    public void Basket_does_not_expose_mutable_internal_lines()
    {
        var basket = new Basket(); basket.Add(Product(), 1);
        var exposed = basket.Lines[0]; exposed.Quantity = 99;
        basket.ItemCount.Should().Be(1);
    }

    [Theory]
    [InlineData(0, 0)] [InlineData(12.90, 0)] [InlineData(1999.99, 0)] [InlineData(2000, 0)]
    [InlineData(2000.01, .002)] [InlineData(10000, 1600)]
    public void Vat_schemes_obey_common_range_contract(decimal taxable, decimal expectedAllowanceVat)
    {
        VatScheme[] schemes = [new StandardVat(), new ReducedVat(), new ReverseChargeVat(), new ExportVat(), new AllowanceVat()];
        foreach (var scheme in schemes)
        {
            var actual = scheme.VatFor(taxable);
            actual.Should().BeGreaterThanOrEqualTo(0m).And.BeLessThanOrEqualTo(taxable, scheme.Name);
        }
        new AllowanceVat().VatFor(taxable).Should().Be(expectedAllowanceVat);
    }

}
