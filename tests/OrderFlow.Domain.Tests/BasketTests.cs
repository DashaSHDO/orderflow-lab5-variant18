using FluentAssertions;
using OrderFlow.Domain;

namespace OrderFlow.Domain.Tests;

public class BasketTests
{
    private static Product Item(int id = 1, decimal price = 12.90m, string name = "Stapler") => new() { Id = id, Name = name, Price = price };

    [Fact]
    public void Add_merges_same_product_and_maintains_order_and_subtotal()
    {
        var basket = new Basket();
        basket.Add(Item(), 2);
        basket.Add(Item(), 3);
        basket.Add(Item(2, 5m, "Paper"), 1);
        basket.Lines.Select(x => x.ProductId).Should().Equal(1, 2);
        basket.Lines[0].Quantity.Should().Be(5);
        basket.ItemCount.Should().Be(6);
        basket.Subtotal.Should().Be(69.50m);
    }

    [Fact]
    public void Add_rejects_null_product_and_negative_price()
    {
        var basket = new Basket();
        var nullAct = () => basket.Add(null!, 1);
        nullAct.Should().Throw<ArgumentNullException>();
        var priceAct = () => basket.Add(Item(price: -0.01m), 1);
        priceAct.Should().Throw<DomainException>().WithMessage("A product price cannot be negative.");
    }

    [Theory]
    [InlineData(0)] [InlineData(101)]
    public void Add_rejects_quantity_outside_inclusive_bounds(int quantity)
        => new Action(() => new Basket().Add(Item(), quantity)).Should().Throw<DomainException>()
            .WithMessage("The quantity of Stapler must be between 1 and 100.");

    [Fact]
    public void Add_rejects_total_overflow_past_quantity_limit_without_mutation()
    {
        var basket = new Basket(); basket.Add(Item(), 60);
        var act = () => basket.Add(Item(), 41);
        act.Should().Throw<DomainException>();
        basket.ItemCount.Should().Be(60);
    }

    [Fact]
    public void ChangeQuantity_sets_existing_line_and_rejects_missing_product()
    {
        var basket = new Basket(); basket.Add(Item(), 2);
        basket.ChangeQuantity(1, 7);
        basket.Lines[0].Quantity.Should().Be(7);
        var act = () => basket.ChangeQuantity(99, 1);
        act.Should().Throw<DomainException>().WithMessage("Product 99 is not in the basket.");
    }

    [Theory]
    [InlineData(0)] [InlineData(101)]
    public void ChangeQuantity_rejects_zero_and_above_maximum(int quantity)
    {
        var basket = new Basket(); basket.Add(Item(), 1);
        var act = () => basket.ChangeQuantity(1, quantity);
        act.Should().Throw<DomainException>();
        basket.Lines[0].Quantity.Should().Be(1);
    }

    [Fact]
    public void Remove_is_idempotent_for_existing_and_missing_product()
    {
        var basket = new Basket(); basket.Add(Item(), 2); basket.Add(Item(2), 1);
        basket.Remove(1); basket.Remove(1); basket.Remove(999);
        basket.Lines.Select(x => x.ProductId).Should().Equal(2);
        basket.ItemCount.Should().Be(1);
    }

    [Fact]
    public void Lines_are_defensive_copies_and_empty_basket_is_consistent()
    {
        var basket = new Basket();
        basket.ItemCount.Should().Be(0); basket.Subtotal.Should().Be(0m); basket.Lines.Should().BeEmpty();
        basket.Add(Item(), 1);
        var copy = basket.Lines[0]; copy.Quantity = 99; copy.UnitPrice = 0;
        basket.Lines[0].Quantity.Should().Be(1); basket.Subtotal.Should().Be(12.90m);
    }
}
