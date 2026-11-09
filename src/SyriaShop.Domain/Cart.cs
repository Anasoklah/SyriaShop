namespace SyriaShop.Domain;

public sealed class Cart : Entity
{
    private const int InitialQuantity = 1;

    private readonly List<CartItem> _items = [];

    private Cart(Guid ownerId)
    {
        OwnerId = ownerId;
    }

    public Guid OwnerId { get; private set; }

    public ICollection<CartItem> Items => _items;

    public decimal Total => _items.Sum(i => i.LineTotal);

    public static Cart Create(Guid ownerUserId)
    {
        if (ownerUserId == Guid.Empty)
        {
            throw new DomainException("Cart owner id must not be empty.");
        }

        return new Cart(ownerUserId);
    }

    public CartItem AddOrUpdateItem(Guid productId, int quantity, string productNameEn, string productNameAr, decimal unitPrice)
    {
        var item = GetOrCreateItem(productId, productNameEn, productNameAr, unitPrice);

        item.SetQuantity(quantity);

        return item;
    }

    public void UpdateItemQuantity(Guid itemId, int quantity)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException("Cart item not found.");

        item.SetQuantity(quantity);
    }

    public void RemoveItem(Guid itemId)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId);

        if (item is null)
        {
            return;
        }

        _items.Remove(item);
    }

    public void Clear()
    {
        _items.Clear();
    }

    private CartItem GetOrCreateItem(Guid productId, string productNameEn, string productNameAr, decimal unitPrice)
    {
        var existing = _items.FirstOrDefault(i => i.ProductId == productId);

        if (existing is not null)
        {
            existing.SetSnapshot(productNameEn, productNameAr, unitPrice);

            return existing;
        }

        var created = CartItem.Create(Id, productId, quantity: InitialQuantity, productNameEn, productNameAr, unitPrice);
        _items.Add(created);

        return created;
    }
}
