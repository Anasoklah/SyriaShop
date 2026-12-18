namespace SyriaShop.Domain;

public sealed class Cart : Entity
{
    private const int InitialQuantity = 1;

    private Cart(Guid ownerId)
    {
        OwnerId = ownerId;
    }

    public Guid OwnerId { get; private set; }

    public ICollection<CartItem> Items { get; } = [];

    public decimal Total => Items.Sum(i => i.LineTotal);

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
        var item = Items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException("Cart item not found.");

        item.SetQuantity(quantity);
    }

    public void RemoveItem(Guid itemId)
    {
        var item = Items.FirstOrDefault(i => i.Id == itemId);

        if (item is null)
        {
            return;
        }

        Items.Remove(item);
    }

    public void Clear()
    {
        Items.Clear();
    }

    private CartItem GetOrCreateItem(Guid productId, string productNameEn, string productNameAr, decimal unitPrice)
    {
        var existing = Items.FirstOrDefault(i => i.ProductId == productId);

        if (existing is not null)
        {
            existing.SetSnapshot(productNameEn, productNameAr, unitPrice);

            return existing;
        }

        var created = CartItem.Create(Id, productId, quantity: InitialQuantity, productNameEn, productNameAr, unitPrice);
        Items.Add(created);

        return created;
    }
}
