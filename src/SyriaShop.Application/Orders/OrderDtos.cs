using SyriaShop.Domain;

namespace SyriaShop.Application.Orders;

public record OrderResponse(Guid Id, OrderStatus Status, string PaymentMethod, decimal Total,
    string ShippingAddressEn, string ShippingAddressAr, string Phone, string? Note,
    DateTimeOffset StatusChangedAt, DateTimeOffset CreatedAt, IReadOnlyCollection<OrderItemResponse> Items);

public record OrderItemResponse(Guid ProductId, string ProductNameEn, string ProductNameAr,
    decimal UnitPrice, int Quantity, decimal LineTotal);

public record OrderListItemResponse(Guid Id, OrderStatus Status, string PaymentMethod, decimal Total,
    DateTimeOffset CreatedAt, int ItemCount);

public record CheckoutRequest(
    string ShippingAddressEn,
    string ShippingAddressAr,
    string Phone,
    string? Note,
    string PaymentMethod);

public record AdminUpdateOrderStatusRequest(OrderStatus NewStatus);
