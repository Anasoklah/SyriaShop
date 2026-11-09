using SyriaShop.Application.Catalog;
using SyriaShop.Application.Exceptions;
using SyriaShop.Domain;

namespace SyriaShop.Application.Cart;

public sealed class CartService(
    ICartRepository cartRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork) : ICartService
{
    public async Task<CartResponse> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetOrCreateByUserIdAsync(customerId, cancellationToken);
        cart ??= Cart.Create(customerId);

        cartRepository.Add(cart);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToResponse(cart);
    }

    public async Task<CartResponse> AddItemAsync(Guid customerId, AddToCartRequest request, CancellationToken cancellationToken = default)
    {
        var product = await productRepository.GetByIdAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException($"Product '{request.ProductId}' does not exist.");

        if (!product.IsActive)
        {
            throw new ConflictException($"Product '{product.Slug}' is not available.");
        }

        if (product.Stock == 0)
        {
            throw new ConflictException($"Product '{product.Slug}' is out of stock.");
        }

        var cart = await cartRepository.GetOrCreateByUserIdAsync(customerId, cancellationToken);

        cartRepository.AddItemAsync(cart, request.ProductId, request.Quantity,
            product.NameEn, product.NameAr, product.Price, cancellationToken);

        return ToResponse(cart);
    }

    public async Task<CartResponse> UpdateItemQuantityAsync(Guid customerId, Guid itemId,
        UpdateCartItemRequest request, CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetOrCreateByUserIdAsync(customerId, cancellationToken)
            ?? Cart.Create(customerId);

        var updated = await cartRepository.UpdateItemQuantityAsync(cart.Id, itemId, request.Quantity, cancellationToken);

        if (!updated)
        {
            throw new NotFoundException($"Cart item '{itemId}' is not in the cart.");
        }

        return ToResponse(cart);
    }

    public async Task RemoveItemAsync(Guid customerId, Guid itemId, CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetOrCreateByUserIdAsync(customerId, cancellationToken)
            ?? Cart.Create(customerId);

        var removed = await cartRepository.RemoveItemAsync(cart.Id, itemId, cancellationToken);

        if (!removed)
        {
            throw new NotFoundException($"Cart item '{itemId}' is not in the cart.");
        }
    }

    public async Task ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var cart = await cartRepository.GetOrCreateByUserIdAsync(customerId, cancellationToken)
            ?? Cart.Create(customerId);

        await cartRepository.ClearAsync(cart.Id, cancellationToken);
    }

    private static CartResponse ToResponse(Cart cart) =>
        new(
            cart.Id,
            cart.Items
                .OrderBy(i => i.CreatedAt)
                .Select(i => new CartItemResponse(
                    i.Id, i.ProductId, i.ProductNameEn, i.ProductNameAr,
                    i.UnitPrice, i.Quantity, i.LineTotal))
                .ToList(),
            cart.Total);
}
