using System.Diagnostics;

namespace OrderFlow.Domain;

/// <summary>
/// The lines of an intended order, as the quote operation collects them before the quote is computed (release 1.4).
/// A product appears on one line; adding it again adds to that line's quantity. The quote page follows in the next release.
/// </summary>
public sealed class Basket
{
    private readonly List<OrderLine> _lines = new();

    /// <summary>The lines, one per product, in the order the products were first added.</summary>
    public IReadOnlyList<OrderLine> Lines => _lines.Select(Copy).ToArray();

    /// <summary>The number of items over all lines.</summary>
    public int ItemCount => _lines.Sum(l => l.Quantity);

    /// <summary>The sum of unit price × quantity over the lines.</summary>
    public decimal Subtotal => _lines.Sum(l => l.UnitPrice * l.Quantity);

    /// <summary>Adds one product line or increases its existing quantity.</summary>
    /// <param name="product">A non-null product with a non-negative price.</param>
    /// <param name="quantity">A quantity from 1 through 100; the merged line must also remain at most 100.</param>
    /// <exception cref="ArgumentNullException">The product is null.</exception>
    /// <exception cref="DomainException">The price or quantity violates the basket contract.</exception>
    public void Add(Product product, int quantity)
    {
        ArgumentNullException.ThrowIfNull(product);
        ValidateQuantity(quantity, product.Name);
        if (product.Price < 0m) throw new DomainException("A product price cannot be negative.");
        var line = _lines.FirstOrDefault(l => l.ProductId == product.Id);
        if (line is null)
            _lines.Add(new OrderLine
            {
                ProductId = product.Id, Product = product, ProductName = product.Name, UnitPrice = product.Price, Quantity = quantity,
            });
        else
        {
            ValidateQuantity(checked(line.Quantity + quantity), line.ProductName);
            line.Quantity += quantity;
        }
        AssertInvariants();
    }

    /// <summary>Sets the quantity of an existing product line.</summary>
    /// <param name="productId">The identifier of a product already in the basket.</param>
    /// <param name="quantity">A quantity from 1 through 100; zero is rejected rather than interpreted as removal.</param>
    /// <exception cref="DomainException">The product is missing or the quantity is outside 1–100.</exception>
    public void ChangeQuantity(int productId, int quantity)
    {
        var line = _lines.FirstOrDefault(l => l.ProductId == productId)
            ?? throw new DomainException($"Product {productId} is not in the basket.");
        ValidateQuantity(quantity, line.ProductName);
        line.Quantity = quantity;
        AssertInvariants();
    }

    /// <summary>Removes a product line. Removing an absent product is a harmless no-op.</summary>
    /// <param name="productId">The identifier to remove.</param>
    public void Remove(int productId)
    {
        _lines.RemoveAll(l => l.ProductId == productId);
        AssertInvariants();
    }

    /// <summary>The quote of the basket under the given policy, for a customer of the given tier.</summary>
    public Quote QuoteFor(CustomerTier tier, string? promoCode, bool isFirstOrder, QuoteRules rules) =>
        Quoting.Calculate(_lines, tier, promoCode, isFirstOrder, rules);

    private static void ValidateQuantity(int quantity, string productName)
    {
        if (quantity is < 1 or > 100) throw new DomainException($"The quantity of {productName} must be between 1 and 100.");
    }

    private static OrderLine Copy(OrderLine line) => new()
    {
        ProductId = line.ProductId, Product = line.Product, ProductName = line.ProductName,
        UnitPrice = line.UnitPrice, Quantity = line.Quantity
    };

    [Conditional("DEBUG")]
    private void AssertInvariants()
    {
        Debug.Assert(_lines.All(l => l.Quantity is >= 1 and <= 100 && l.UnitPrice >= 0m));
        Debug.Assert(_lines.Select(l => l.ProductId).Distinct().Count() == _lines.Count);
        Debug.Assert(ItemCount == _lines.Sum(l => l.Quantity));
        Debug.Assert(Subtotal == _lines.Sum(l => l.UnitPrice * l.Quantity));
    }
}
