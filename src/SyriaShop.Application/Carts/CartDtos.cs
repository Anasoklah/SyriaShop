using SyriaShop.Domain;

namespace SyriaShop.Application.Carts;

public record CartResponse(Guid Id, IReadOnlyCollection<CartItemResponse> Items, decimal Total);

public record CartItemResponse(Guid ItemId, Guid ProductId, string ProductNameEn, string ProductNameAr,
    decimal UnitPrice, int Quantity, decimal LineTotal);

public record AddToCartRequest(Guid ProductId, int Quantity);

public record UpdateCartItemRequest(int Quantity);
