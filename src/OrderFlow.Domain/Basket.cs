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

    /// <summary>Adds a quantity of a product. A product already in the basket gets the quantity added to its line.</summary>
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

    /// <summary>Sets the quantity on a product's line.</summary>
    public void ChangeQuantity(int productId, int quantity)
    {
        var line = _lines.FirstOrDefault(l => l.ProductId == productId)
            ?? throw new DomainException($"Product {productId} is not in the basket.");
        ValidateQuantity(quantity, line.ProductName);
        line.Quantity = quantity;
        AssertInvariants();
    }

    /// <summary>Takes a product's line out of the basket.</summary>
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
