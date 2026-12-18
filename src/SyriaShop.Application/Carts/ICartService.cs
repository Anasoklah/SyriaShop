namespace SyriaShop.Application.Carts;

public interface ICartService
{
    Task<CartResponse> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<CartResponse> AddItemAsync(Guid customerId, AddToCartRequest request, CancellationToken cancellationToken = default);

    Task<CartResponse> UpdateItemQuantityAsync(Guid customerId, Guid itemId, UpdateCartItemRequest request, CancellationToken cancellationToken = default);

    Task RemoveItemAsync(Guid customerId, Guid itemId, CancellationToken cancellationToken = default);

    Task ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default);
}
