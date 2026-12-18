using SyriaShop.Application.Catalog;
using SyriaShop.Domain;

namespace SyriaShop.Application.Orders;

public interface IOrderRepository
{
    Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default);

    Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<Order?> GetByIdForAdminAsync(Guid orderId, CancellationToken cancellationToken = default);

    Task<PagedResponse<OrderListItemResponse>> GetByCustomerIdAsync(Guid customerId, int page, int pageSize, CancellationToken cancellationToken = default);

    Task<PagedResponse<OrderListItemResponse>> AdminGetOrdersAsync(int page, int pageSize, OrderStatus? status, CancellationToken cancellationToken = default);

    Task<bool> DecrementStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);

    Task RestoreStockForOrderAsync(Order order, CancellationToken cancellationToken = default);
}
