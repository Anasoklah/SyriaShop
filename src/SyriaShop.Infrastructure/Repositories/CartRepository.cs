using Microsoft.EntityFrameworkCore;
using SyriaShop.Application;
using SyriaShop.Application.Cart;
using SyriaShop.Domain;

namespace SyriaShop.Infrastructure.Repositories;

public sealed class CartRepository(AppDbContext context, IUnitOfWork unitOfWork) : ICartRepository
{
    public async Task<Cart?> GetOrCreateByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var cart = await context.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.OwnerId == userId, cancellationToken);

        if (cart is not null)
        {
            return cart;
        }

        cart = Cart.Create(userId);
        context.Add(cart);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return cart;
    }

    public Task<Cart?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        context.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<CartItem?> AddItemAsync(Cart cart, Guid productId, int quantity,
        string productNameEn, string productNameAr, decimal unitPrice, CancellationToken cancellationToken = default)
    {
        var item = cart.AddOrUpdateItem(productId, quantity, productNameEn, productNameAr, unitPrice);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return item;
    }

    public async Task<bool> UpdateItemQuantityAsync(Guid cartId, Guid itemId, int quantity, CancellationToken cancellationToken = default)
    {
        var cart = await GetByIdAsync(cartId, cancellationToken);

        if (cart is null || cart.Items.All(i => i.Id != itemId))
        {
            return false;
        }

        cart.UpdateItemQuantity(itemId, quantity);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<bool> RemoveItemAsync(Guid cartId, Guid itemId, CancellationToken cancellationToken = default)
    {
        var cart = await GetByIdAsync(cartId, cancellationToken);

        if (cart is null || cart.Items.All(i => i.Id != itemId))
        {
            return false;
        }

        cart.RemoveItem(itemId);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task ClearAsync(Guid cartId, CancellationToken cancellationToken = default)
    {
        var cart = await GetByIdAsync(cartId, cancellationToken);

        if (cart is null)
        {
            return;
        }

        cart.Clear();

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public void Add(Cart cart) => context.Add(cart);

    public void AddRange(CartItem[] items)
    {
        foreach (var item in items)
        {
            context.CartItems.Add(item);
        }
    }

    public void RemoveRange(CartItem[] items)
    {
        foreach (var item in items)
        {
            context.CartItems.Remove(item);
        }
    }
}
