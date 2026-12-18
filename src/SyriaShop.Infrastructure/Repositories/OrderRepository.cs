using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SyriaShop.Application.Catalog;
using SyriaShop.Application.Orders;
using SyriaShop.Domain;

namespace SyriaShop.Infrastructure.Repositories;

public sealed class OrderRepository(AppDbContext context) : IOrderRepository
{
    private const string DecrementStockSql =
        "UPDATE Products SET Stock = Stock - @quantity WHERE Id = @productId AND Stock >= @quantity";

    private const string RestoreStockSql =
        "UPDATE Products SET Stock = Stock + @quantity WHERE Id = @productId";

    public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        context.Orders.Add(order);

        await context.SaveChangesAsync(cancellationToken);

        return order;
    }

    public Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        context.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

    public Task<Order?> GetByIdForAdminAsync(Guid orderId, CancellationToken cancellationToken = default) =>
        context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

    public async Task<PagedResponse<OrderListItemResponse>> GetByCustomerIdAsync(
        Guid customerId, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = context.Orders
            .AsNoTracking()
            .Where(o => o.CustomerId == customerId);

        var ordered = query.OrderByDescending(o => o.CreatedAt);

        var totalCount = await ordered.CountAsync(cancellationToken);

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderListItemResponse(
                o.Id,
                o.Status,
                o.PaymentMethod,
                o.Total,
                o.CreatedAt,
                o.Items.Count))
            .ToListAsync(cancellationToken);

        return new PagedResponse<OrderListItemResponse>(items, page, pageSize, totalCount);
    }

    public async Task<PagedResponse<OrderListItemResponse>> AdminGetOrdersAsync(
        int page, int pageSize, OrderStatus? status, CancellationToken cancellationToken = default)
    {
        var baseQuery = context.Orders.AsNoTracking();

        if (status is { } filter)
        {
            baseQuery = baseQuery.Where(o => o.Status == filter);
        }

        var ordered = baseQuery.OrderByDescending(o => o.CreatedAt);

        var totalCount = await ordered.CountAsync(cancellationToken);

        var items = await ordered
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new OrderListItemResponse(
                o.Id,
                o.Status,
                o.PaymentMethod,
                o.Total,
                o.CreatedAt,
                o.Items.Count))
            .ToListAsync(cancellationToken);

        return new PagedResponse<OrderListItemResponse>(items, page, pageSize, totalCount);
    }

    public async Task<bool> DecrementStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        var affected = await context.Database.ExecuteSqlRawAsync(
            DecrementStockSql,
            [new SqlParameter("@quantity", quantity), new SqlParameter("@productId", productId)],
            cancellationToken);

        return affected > 0;
    }

    public async Task RestoreStockForOrderAsync(Order order, CancellationToken cancellationToken = default)
    {
        foreach (var item in order.Items.OrderBy(i => i.ProductId))
        {
            await context.Database.ExecuteSqlRawAsync(
                RestoreStockSql,
                [new SqlParameter("@quantity", item.Quantity), new SqlParameter("@productId", item.ProductId)],
                cancellationToken);
        }
    }
}
