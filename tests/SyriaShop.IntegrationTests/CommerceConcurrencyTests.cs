using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using SyriaShop.Application;
using SyriaShop.Application.Carts;
using SyriaShop.Application.Catalog;
using SyriaShop.Application.Exceptions;
using SyriaShop.Application.Orders;
using SyriaShop.Domain;
using SyriaShop.Infrastructure;
using SyriaShop.Infrastructure.Identity;
using SyriaShop.Infrastructure.Repositories;

namespace SyriaShop.IntegrationTests;

// Opt-in SQL suite: never loads the application's .env or connection string.
// Set SYRIASHOP_CONCURRENCY_TEST_SERVER_CONNECTION for a disposable SQL Server.
// The database name is always replaced with a unique test-only database.
public sealed class CommerceConcurrencyTests : IAsyncLifetime
{
    private string _connectionString = string.Empty;
    private readonly Guid _customerId = Guid.NewGuid();
    private Guid _productId;
    private Guid _otherProductId;
    private Guid _categoryId;
    private readonly CheckoutRequest _request = new("address", "عنوان", "123", null, "CashOnDelivery");

    public async Task InitializeAsync()
    {
        var connection = Environment.GetEnvironmentVariable("SYRIASHOP_CONCURRENCY_TEST_SERVER_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
        {
            throw new InvalidOperationException("Provide an isolated SQL Server using SYRIASHOP_CONCURRENCY_TEST_SERVER_CONNECTION. Application SQL is never used.");
        }

        _connectionString = new SqlConnectionStringBuilder(connection)
        {
            InitialCatalog = $"SyriaShopConcurrencyTests_{Guid.NewGuid():N}"
        }.ConnectionString;
        await using var context = NewContext();
        await context.Database.EnsureCreatedAsync();
        context.Users.Add(new ApplicationUser { Id = _customerId, UserName = $"test-{_customerId:N}" });
        var category = Category.Create("Concurrency", "تزامن", $"concurrency-{Guid.NewGuid():N}");
        _categoryId = category.Id;
        var product = Product.Create(category.Id, "Product", "منتج", 10m, 10, $"product-{Guid.NewGuid():N}");
        var other = Product.Create(category.Id, "Other", "آخر", 20m, 10, $"other-{Guid.NewGuid():N}");
        _productId = product.Id;
        _otherProductId = other.Id;
        context.AddRange(category, product, other);
        await context.SaveChangesAsync();
        await NewCartService(context).AddItemAsync(_customerId, new AddToCartRequest(_productId, 2));
    }

    public async Task DisposeAsync()
    {
        if (_connectionString.Length == 0) return;
        await using var context = NewContext();
        await context.Database.EnsureDeletedAsync();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task CompetingStatusChanges_OnlyOneWinsAndStockIsRestoredAtMostOnce(bool confirm, bool adminCancel)
    {
        Guid orderId;
        await using (var setup = NewContext())
        {
            orderId = (await NewOrderService(setup).CheckoutAsync(_customerId, _request)).Id;
        }

        await using var first = NewContext();
        await using var second = NewContext();
        // Both requests have observed Pending before either status write can happen.
        await first.Orders.Include(o => o.Items).SingleAsync(o => o.Id == orderId);
        await second.Orders.Include(o => o.Items).SingleAsync(o => o.Id == orderId);
        var results = await Task.WhenAll(
            AttemptAsync(() => NewOrderService(first).CancelOrderAsync(orderId, _customerId, false)),
            AttemptAsync(() => confirm
                ? NewOrderService(second).AdminUpdateStatusAsync(orderId, new(OrderStatus.Confirmed))
                : adminCancel
                    ? NewOrderService(second).AdminUpdateStatusAsync(orderId, new(OrderStatus.Cancelled))
                    : NewOrderService(second).CancelOrderAsync(orderId, _customerId, false)));

        Assert.Single(results, success => success);
        await using var verify = NewContext();
        var status = (await verify.Orders.SingleAsync(o => o.Id == orderId)).Status;
        Assert.Contains(status, confirm ? new[] { OrderStatus.Cancelled, OrderStatus.Confirmed } : new[] { OrderStatus.Cancelled });
        Assert.Equal(status == OrderStatus.Cancelled ? 10 : 8,
            (await verify.Products.SingleAsync(p => p.Id == _productId)).Stock);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CheckoutAndCartMutation_AreSerializedWithoutLosingSuccessfulMutation(bool editFirst)
    {
        await using var holder = NewContext();
        await using var waiter = NewContext();
        var gate = new GatedUnitOfWork(new UnitOfWork(holder), pauseAfterLock: true);
        var observer = new GatedUnitOfWork(new UnitOfWork(waiter), pauseAfterLock: false);
        Task holding = editFirst
            ? NewCartService(holder, gate).AddItemAsync(_customerId, new(_productId, 3))
            : NewOrderService(holder, gate).CheckoutAsync(_customerId, _request);
        await gate.Acquired.Task.WaitAsync(TimeSpan.FromSeconds(15));
        Task waiting = editFirst
            ? NewOrderService(waiter, observer).CheckoutAsync(_customerId, _request)
            : NewCartService(waiter, observer).AddItemAsync(_customerId, new(_productId, 1));
        await observer.Attempted.Task.WaitAsync(TimeSpan.FromSeconds(15));
        gate.Release.TrySetResult();
        await Task.WhenAll(holding, waiting).WaitAsync(TimeSpan.FromSeconds(20));

        await using var verify = NewContext();
        var order = await verify.Orders.Include(o => o.Items).SingleAsync(o => o.CustomerId == _customerId);
        var cart = await verify.Carts.Include(c => c.Items).SingleAsync(c => c.OwnerId == _customerId);
        Assert.Equal(editFirst ? 3 : 2, Assert.Single(order.Items).Quantity);
        if (editFirst) Assert.Empty(cart.Items);
        else Assert.Equal(1, Assert.Single(cart.Items).Quantity);
    }

    [Fact]
    public async Task TwoCheckouts_OneOrderAndOneControlledEmptyCartError()
    {
        await using var first = NewContext();
        await using var second = NewContext();
        var gate = new GatedUnitOfWork(new UnitOfWork(first), true);
        var observer = new GatedUnitOfWork(new UnitOfWork(second), false);
        var winner = NewOrderService(first, gate).CheckoutAsync(_customerId, _request);
        await gate.Acquired.Task.WaitAsync(TimeSpan.FromSeconds(15));
        var loser = NewOrderService(second, observer).CheckoutAsync(_customerId, _request);
        await observer.Attempted.Task.WaitAsync(TimeSpan.FromSeconds(15));
        gate.Release.TrySetResult();
        await winner;
        await Assert.ThrowsAsync<DomainException>(() => loser);
        await using var verify = NewContext();
        Assert.Single(await verify.Orders.Where(o => o.CustomerId == _customerId).ToListAsync());
        Assert.Equal(8, (await verify.Products.SingleAsync(p => p.Id == _productId)).Stock);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task StaleAdministrativeStockWrite_ConflictsAfterSaleOrCancellation(bool cancel)
    {
        Guid orderId;
        await using (var setup = NewContext())
        {
            orderId = (await NewOrderService(setup).CheckoutAsync(_customerId, _request)).Id;
        }
        await using var admin = NewContext();
        var staleProduct = await admin.Products.SingleAsync(p => p.Id == _productId);
        await using (var concurrent = NewContext())
        {
            if (cancel) await NewOrderService(concurrent).CancelOrderAsync(orderId, _customerId, false);
            else
            {
                await NewCartService(concurrent).AddItemAsync(_customerId, new(_productId, 1));
                await NewOrderService(concurrent).CheckoutAsync(_customerId, _request);
            }
        }

        var service = new ProductService(new ProductRepository(admin), new CategoryRepository(admin), new UnitOfWork(admin));
        await Assert.ThrowsAsync<ConflictException>(() => service.UpdateAsync(_productId,
            new ProductUpdateRequest(_categoryId, "Changed", "معدل", 10m, staleProduct.Stock + 5, true)));
        await using var verify = NewContext();
        var product = await verify.Products.SingleAsync(p => p.Id == _productId);
        Assert.Equal(cancel ? 10 : 7, product.Stock);
        Assert.Equal("Product", product.NameEn);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task CheckoutFailureAfterPersistingOrder_RollsBackOrderCartAndAllStock(int successfulDecrements)
    {
        await using (var setup = NewContext())
        {
            await NewCartService(setup).AddItemAsync(_customerId, new(_otherProductId, 1));
        }
        await using (var failing = NewContext())
        {
            var repository = new FailingOrderRepository(new OrderRepository(failing), successfulDecrements);
            var service = NewOrderService(failing, repository: repository);
            await Assert.ThrowsAsync<ConflictException>(() => service.CheckoutAsync(_customerId, _request));
            Assert.True(repository.OrderPersisted);
            Assert.Equal(successfulDecrements, repository.SuccessfulDecrements);
        }

        await using var verify = NewContext();
        Assert.Empty(await verify.Orders.Where(o => o.CustomerId == _customerId).ToListAsync());
        var cart = await verify.Carts.Include(c => c.Items).SingleAsync(c => c.OwnerId == _customerId);
        Assert.Equal(2, cart.Items.Single(i => i.ProductId == _productId).Quantity);
        Assert.Equal(1, cart.Items.Single(i => i.ProductId == _otherProductId).Quantity);
        Assert.All(await verify.Products.Where(p => p.Id == _productId || p.Id == _otherProductId).ToListAsync(),
            product => Assert.Equal(10, product.Stock));
    }

    private AppDbContext NewContext() => new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(_connectionString).Options);

    private static CartService NewCartService(AppDbContext context, IUnitOfWork? unitOfWork = null) =>
        new(new CartRepository(context, unitOfWork ?? new UnitOfWork(context)), new ProductRepository(context), unitOfWork ?? new UnitOfWork(context));

    private static OrderService NewOrderService(AppDbContext context, IUnitOfWork? unitOfWork = null, IOrderRepository? repository = null) =>
        new(repository ?? new OrderRepository(context), new CartRepository(context, unitOfWork ?? new UnitOfWork(context)),
            new ProductRepository(context), unitOfWork ?? new UnitOfWork(context));

    private static async Task<bool> AttemptAsync(Func<Task<OrderResponse>> action)
    {
        try { await action(); return true; }
        catch (ConflictException) { return false; }
    }

    private sealed class GatedUnitOfWork(IUnitOfWork inner, bool pauseAfterLock) : IUnitOfWork
    {
        public TaskCompletionSource Attempted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Acquired { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task AcquireCartLockAsync(Guid customerId, CancellationToken cancellationToken = default)
        {
            Attempted.TrySetResult();
            await inner.AcquireCartLockAsync(customerId, cancellationToken);
            Acquired.TrySetResult();
            if (pauseAfterLock) await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
        }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => inner.SaveChangesAsync(cancellationToken);
        public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => inner.BeginTransactionAsync(cancellationToken);
    }

    private sealed class FailingOrderRepository(IOrderRepository inner, int failAfter) : IOrderRepository
    {
        public bool OrderPersisted { get; private set; }
        public int SuccessfulDecrements { get; private set; }
        public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
        {
            var saved = await inner.CreateAsync(order, cancellationToken);
            OrderPersisted = true;
            return saved;
        }
        public async Task<bool> DecrementStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
        {
            if (SuccessfulDecrements == failAfter) return false;
            var result = await inner.DecrementStockAsync(productId, quantity, cancellationToken);
            if (result) SuccessfulDecrements++;
            return result;
        }
        public Task<Order?> GetByIdAsync(Guid orderId, CancellationToken cancellationToken = default) => inner.GetByIdAsync(orderId, cancellationToken);
        public Task<Order?> GetByIdForAdminAsync(Guid orderId, CancellationToken cancellationToken = default) => inner.GetByIdForAdminAsync(orderId, cancellationToken);
        public Task<PagedResponse<OrderListItemResponse>> GetByCustomerIdAsync(Guid customerId, int page, int pageSize, CancellationToken cancellationToken = default) => inner.GetByCustomerIdAsync(customerId, page, pageSize, cancellationToken);
        public Task<PagedResponse<OrderListItemResponse>> AdminGetOrdersAsync(int page, int pageSize, OrderStatus? status, CancellationToken cancellationToken = default) => inner.AdminGetOrdersAsync(page, pageSize, status, cancellationToken);
        public Task RestoreStockForOrderAsync(Order order, CancellationToken cancellationToken = default) => inner.RestoreStockForOrderAsync(order, cancellationToken);
    }
}
