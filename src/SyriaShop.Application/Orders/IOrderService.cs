using SyriaShop.Application.Catalog;
using SyriaShop.Domain;

namespace SyriaShop.Application.Orders;

public interface IOrderService
{
    Task<OrderResponse> CheckoutAsync(Guid customerId, CheckoutRequest request, CancellationToken cancellationToken = default);

    Task<PagedResponse<OrderListItemResponse>> GetCustomerOrdersAsync(Guid customerId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default);

    Task<OrderResponse> GetOrderDetailAsync(Guid orderId, Guid customerId, bool isAdmin, CancellationToken cancellationToken = default);

    Task<OrderResponse> CancelOrderAsync(Guid orderId, Guid customerId, bool isAdmin, CancellationToken cancellationToken = default);

    Task<PagedResponse<OrderListItemResponse>> AdminGetOrdersAsync(int page = 1, int pageSize = 20, OrderStatus? status = null, CancellationToken cancellationToken = default);

    Task<OrderResponse> AdminGetOrderDetailAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<OrderResponse> AdminUpdateStatusAsync(Guid orderId, AdminUpdateOrderStatusRequest request, CancellationToken cancellationToken = default);
}
