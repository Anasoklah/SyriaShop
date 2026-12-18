using SyriaShop.Application.Carts;
using SyriaShop.Application.Catalog;
using SyriaShop.Application.Exceptions;
using SyriaShop.Domain;

namespace SyriaShop.Application.Orders;

public sealed class OrderService(
    IOrderRepository orderRepository,
    ICartRepository cartRepository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork) : IOrderService
{
    private const string CashOnDelivery = "CashOnDelivery";
    private const int MinPageSize = 1;
    private const int MaxPageSize = 100;

    public async Task<OrderResponse> CheckoutAsync(Guid customerId, CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        if (!string.Equals(request.PaymentMethod, CashOnDelivery, StringComparison.Ordinal))
        {
            throw new DomainException($"Payment method '{request.PaymentMethod}' is not supported. Only '{CashOnDelivery}' is accepted.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await unitOfWork.AcquireCartLockAsync(customerId, cancellationToken);

        var cart = await cartRepository.GetOrCreateByUserIdAsync(customerId, cancellationToken);

        if (cart.Items.Count == 0)
        {
            throw new DomainException("Cart is empty.");
        }

        var pricedItems = await RepriceItemsAsync(cart, cancellationToken);
        var lines = pricedItems.Select(p => new OrderLine(p.productId, p.nameEn, p.nameAr, p.price, p.quantity));

        var order = Order.CreateForCheckout(
            customerId,
            lines,
            request.ShippingAddressEn,
            request.ShippingAddressAr,
            request.Phone,
            request.Note,
            request.PaymentMethod);

        var saved = await orderRepository.CreateAsync(order, cancellationToken);

        cart.Clear();

        foreach (var item in saved.Items.OrderBy(i => i.ProductId))
        {
            var decremented = await orderRepository.DecrementStockAsync(item.ProductId, item.Quantity, cancellationToken);

            if (!decremented)
            {
                await transaction.RollbackAsync(cancellationToken);

                throw new ConflictException($"Insufficient stock for product '{item.ProductNameEn}'.");
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToResponse(saved);
    }

    public async Task<PagedResponse<OrderListItemResponse>> GetCustomerOrdersAsync(Guid customerId, int page = 1, int pageSize = 20, CancellationToken cancellationToken = default)
    {
        ValidatePaging(page, pageSize);

        return await orderRepository.GetByCustomerIdAsync(customerId, page, pageSize, cancellationToken);
    }

    public async Task<OrderResponse> GetOrderDetailAsync(Guid orderId, Guid customerId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdForAdminAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order '{orderId}' does not exist.");

        if (!isAdmin && order.CustomerId != customerId)
        {
            throw new NotFoundException($"Order '{orderId}' does not exist.");
        }

        return ToResponse(order);
    }

    public async Task<OrderResponse> CancelOrderAsync(Guid orderId, Guid customerId, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order '{orderId}' does not exist.");

        if (!isAdmin && order.CustomerId != customerId)
        {
            throw new NotFoundException($"Order '{orderId}' does not exist.");
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            order.Cancel();
        }
        catch (DomainException ex)
        {
            throw new ConflictException(ex.Message);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        await orderRepository.RestoreStockForOrderAsync(order, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return ToResponse(order);
    }

    public async Task<PagedResponse<OrderListItemResponse>> AdminGetOrdersAsync(int page = 1, int pageSize = 20, OrderStatus? status = null, CancellationToken cancellationToken = default)
    {
        ValidatePaging(page, pageSize);

        return await orderRepository.AdminGetOrdersAsync(page, pageSize, status, cancellationToken);
    }

    public async Task<OrderResponse> AdminGetOrderDetailAsync(Guid orderId, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdForAdminAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order '{orderId}' does not exist.");

        return ToResponse(order);
    }

    public async Task<OrderResponse> AdminUpdateStatusAsync(Guid orderId, AdminUpdateOrderStatusRequest request, CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken)
            ?? throw new NotFoundException($"Order '{orderId}' does not exist.");

        try
        {
            order.TransitionTo(request.NewStatus);
        }
        catch (DomainException ex)
        {
            throw new ConflictException(ex.Message);
        }

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (order.Status == OrderStatus.Cancelled)
        {
            await orderRepository.RestoreStockForOrderAsync(order, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);

        return ToResponse(order);
    }

    private async Task<List<(Guid productId, string nameEn, string nameAr, decimal price, int quantity)>> RepriceItemsAsync(
        Cart cart, CancellationToken cancellationToken)
    {
        var productIds = cart.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = (await productRepository.GetByIdsAsync(productIds, cancellationToken)).ToDictionary(p => p.Id);

        var result = new List<(Guid, string, string, decimal, int)>();

        foreach (var item in cart.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                throw new ConflictException($"Product '{item.ProductId}' is no longer available.");
            }

            if (!product.IsActive)
            {
                throw new ConflictException($"Product '{product.Slug}' is no longer available.");
            }

            if (product.Stock < item.Quantity)
            {
                throw new ConflictException($"Insufficient stock for product '{product.NameEn}'.");
            }

            result.Add((product.Id, product.NameEn, product.NameAr, product.Price, item.Quantity));
        }

        return result;
    }

    private static void ValidatePaging(int page, int pageSize)
    {
        if (page < 1)
        {
            throw new DomainException("Page must be at least 1.");
        }

        if (pageSize is < MinPageSize or > MaxPageSize)
        {
            throw new DomainException($"Page size must be between {MinPageSize} and {MaxPageSize}.");
        }
    }

    private static OrderResponse ToResponse(Order order) =>
        new(
            order.Id,
            order.Status,
            order.PaymentMethod,
            order.Total,
            order.ShippingAddressEn,
            order.ShippingAddressAr,
            order.Phone,
            order.Note,
            order.StatusChangedAt,
            order.CreatedAt,
            order.Items
                .Select(i => new OrderItemResponse(
                    i.ProductId, i.ProductNameEn, i.ProductNameAr,
                    i.UnitPrice, i.Quantity, i.LineTotal))
                .ToList());
}
