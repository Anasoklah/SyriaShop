using SyriaShop.Domain;

namespace SyriaShop.Application.Carts;

public interface ICartRepository
{
    Task<Cart> GetOrCreateByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Cart?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CartItem> AddItemAsync(Cart cart, Guid productId, int quantity, string productNameEn, string productNameAr, decimal unitPrice, CancellationToken cancellationToken = default);

    Task<bool> UpdateItemQuantityAsync(Guid cartId, Guid itemId, int quantity, CancellationToken cancellationToken = default);

    Task<bool> RemoveItemAsync(Guid cartId, Guid itemId, CancellationToken cancellationToken = default);

    Task ClearAsync(Guid cartId, CancellationToken cancellationToken = default);
}
