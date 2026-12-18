namespace SyriaShop.Domain;

public sealed class OrderItem : Entity
{
    private const int ProductNameMaxLength = 200;

    private OrderItem(Guid orderId, Guid productId, string productNameEn, string productNameAr,
        decimal unitPrice, int quantity)
    {
        OrderId = orderId;
        ProductId = productId;
        ProductNameEn = productNameEn;
        ProductNameAr = productNameAr;
        UnitPrice = unitPrice;
        Quantity = quantity;
        LineTotal = quantity * unitPrice;
    }

    public Order? Order { get; private set; }

    public Guid OrderId { get; private set; }

    public Guid ProductId { get; private set; }

    public string ProductNameEn { get; private set; } = null!;

    public string ProductNameAr { get; private set; } = null!;

    public decimal UnitPrice { get; private set; }

    public int Quantity { get; private set; }

    public decimal LineTotal { get; }

    public static OrderItem Create(Guid orderId, Guid productId, string productNameEn, string productNameAr,
        decimal unitPrice, int quantity)
    {
        if (orderId == Guid.Empty)
        {
            throw new DomainException("Order id must not be empty.");
        }

        if (productId == Guid.Empty)
        {
            throw new DomainException("Product id must not be empty.");
        }

        if (quantity < 1)
        {
            throw new DomainException("Order item quantity must be at least 1.");
        }

        if (unitPrice < 0)
        {
            throw new DomainException("Order item unit price cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(productNameEn) || string.IsNullOrWhiteSpace(productNameAr))
        {
            throw new DomainException("Product name snapshot must not be empty.");
        }

        productNameEn = productNameEn.Trim();
        productNameAr = productNameAr.Trim();

        if (productNameEn.Length > ProductNameMaxLength || productNameAr.Length > ProductNameMaxLength)
        {
            throw new DomainException($"Product name snapshot must be at most {ProductNameMaxLength} characters.");
        }

        return new OrderItem(orderId, productId, productNameEn, productNameAr, unitPrice, quantity);
    }
}
