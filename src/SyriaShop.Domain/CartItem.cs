namespace SyriaShop.Domain;

public sealed class CartItem : Entity
{
    private const int MinQuantity = 1;
    private const int MaxQuantity = 50;
    private const int ProductNameMaxLength = 200;

    private CartItem(Guid cartId, Guid productId, int quantity, string productNameEn, string productNameAr, decimal unitPrice)
    {
        ProductId = productId;
        CartId = cartId;
        Quantity = quantity;
        ProductNameEn = productNameEn;
        ProductNameAr = productNameAr;
        UnitPrice = unitPrice;
    }

    public Cart? Cart { get; private set; }

    public Guid CartId { get; }

    public Guid ProductId { get; }

    public int Quantity { get; private set; }

    public string ProductNameEn { get; private set; } = null!;

    public string ProductNameAr { get; private set; } = null!;

    public decimal UnitPrice { get; private set; }

    public decimal LineTotal => Quantity * UnitPrice;

    public static CartItem Create(Guid cartId, Guid productId, int quantity, string productNameEn, string productNameAr, decimal unitPrice)
    {
        if (cartId == Guid.Empty)
        {
            throw new DomainException("Cart id must not be empty.");
        }

        if (productId == Guid.Empty)
        {
            throw new DomainException("Product id must not be empty.");
        }

        if (quantity is < MinQuantity or > MaxQuantity)
        {
            throw new DomainException($"Cart item quantity must be between {MinQuantity} and {MaxQuantity}.");
        }

        ValidateNameSnapshot(productNameEn, productNameAr);

        return new CartItem(cartId, productId, quantity, productNameEn, productNameAr, unitPrice);
    }

    public void SetQuantity(int quantity)
    {
        if (quantity is < MinQuantity or > MaxQuantity)
        {
            throw new DomainException($"Cart item quantity must be between {MinQuantity} and {MaxQuantity}.");
        }

        Quantity = quantity;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void SetSnapshot(string productNameEn, string productNameAr, decimal unitPrice)
    {
        ValidateNameSnapshot(productNameEn, productNameAr);

        ProductNameEn = productNameEn;
        ProductNameAr = productNameAr;
        UnitPrice = unitPrice;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private static void ValidateNameSnapshot(string productNameEn, string productNameAr)
    {
        if (string.IsNullOrWhiteSpace(productNameEn) || string.IsNullOrWhiteSpace(productNameAr))
        {
            throw new DomainException("Product name snapshot must not be empty.");
        }

        if (productNameEn.Trim().Length > ProductNameMaxLength || productNameAr.Trim().Length > ProductNameMaxLength)
        {
            throw new DomainException($"Product name snapshot must be at most {ProductNameMaxLength} characters.");
        }
    }
}
