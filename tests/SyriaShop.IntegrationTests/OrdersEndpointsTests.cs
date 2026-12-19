using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SyriaShop.Application.Carts;
using SyriaShop.Application.Catalog;
using SyriaShop.Application.Orders;
using SyriaShop.Domain;

namespace SyriaShop.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class OrdersEndpointsTests(CatalogApiFactory factory) : CatalogTestBase(factory)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Checkout_WithValidCart_CreatesOrderClearsCartAndDecrementsStock()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, price: 15000m, stock: 10);
        var customer = await CreateCustomerClientAsync();

        await AddToCartAsync(customer, product.Id, 2);

        var response = await CheckoutAsync(customer);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var order = (await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal("CashOnDelivery", order.PaymentMethod);
        Assert.Equal(30000m, order.Total);

        var item = Assert.Single(order.Items);
        Assert.Equal(product.Id, item.ProductId);
        Assert.Equal(product.NameEn, item.ProductNameEn);
        Assert.Equal(product.NameAr, item.ProductNameAr);
        Assert.Equal(15000m, item.UnitPrice);
        Assert.Equal(2, item.Quantity);
        Assert.Equal(30000m, item.LineTotal);

        var location = response.Headers.Location?.ToString();
        Assert.NotNull(location);
        Assert.EndsWith($"/api/orders/{order.Id}", location, StringComparison.OrdinalIgnoreCase);

        var detail = await customer.GetFromJsonAsync<OrderResponse>($"/api/orders/{order.Id}", JsonOptions);
        Assert.NotNull(detail);
        Assert.Equal(order.Id, detail!.Id);
        Assert.Equal(OrderStatus.Pending, detail.Status);

        var cart = (await customer.GetFromJsonAsync<CartResponse>("/api/cart", JsonOptions))!;
        Assert.Empty(cart.Items);

        var updatedProduct = await GetProductAsync(product.Slug);
        Assert.Equal(8, updatedProduct.Stock);
    }

    [Fact]
    public async Task Checkout_WithEmptyCart_Returns400ProblemDetails()
    {
        var customer = await CreateCustomerClientAsync();

        var response = await CheckoutAsync(customer);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
    }

    [Fact]
    public async Task Checkout_WithUnsupportedPaymentMethod_Returns400AndKeepsCart()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 5);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 2);

        var response = await CheckoutAsync(customer, "Card");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var cart = (await customer.GetFromJsonAsync<CartResponse>("/api/cart", JsonOptions))!;
        Assert.Equal(2, cart.Items.Single().Quantity);

        var orders = (await customer.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders", JsonOptions))!;
        Assert.Equal(0, orders.TotalCount);

        var unchangedProduct = await GetProductAsync(product.Slug);
        Assert.Equal(5, unchangedProduct.Stock);
    }

    [Fact]
    public async Task Checkout_WithMissingShippingAddress_Returns400AndKeepsCart()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 5);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 1);

        var response = await customer.PostAsJsonAsync("/api/orders", new CheckoutRequest(
            " ", "شارع 123", "+963912345678", null, "CashOnDelivery"), JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var cart = (await customer.GetFromJsonAsync<CartResponse>("/api/cart", JsonOptions))!;
        Assert.Single(cart.Items);

        var unchangedProduct = await GetProductAsync(product.Slug);
        Assert.Equal(5, unchangedProduct.Stock);
    }

    [Fact]
    public async Task Checkout_WithUnavailableProduct_Returns409AndKeepsCart()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 5);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 2);

        await UpdateProductAsync(admin, product, isActive: false);

        var response = await CheckoutAsync(customer);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var cart = (await customer.GetFromJsonAsync<CartResponse>("/api/cart", JsonOptions))!;
        Assert.Equal(2, cart.Items.Single().Quantity);

        var orders = (await customer.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders", JsonOptions))!;
        Assert.Equal(0, orders.TotalCount);
    }

    [Fact]
    public async Task Checkout_WithInsufficientStock_Returns409AndLeavesStockAndCartUnchanged()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, price: 1000m, stock: 5);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 4);

        await UpdateProductAsync(admin, product, stock: 2);

        var response = await CheckoutAsync(customer);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var unchangedProduct = await GetProductAsync(product.Slug);
        Assert.Equal(2, unchangedProduct.Stock);

        var cart = (await customer.GetFromJsonAsync<CartResponse>("/api/cart", JsonOptions))!;
        Assert.Equal(4, cart.Items.Single().Quantity);

        var orders = (await customer.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders", JsonOptions))!;
        Assert.Equal(0, orders.TotalCount);
    }

    [Fact]
    public async Task Checkout_RepricesUsingCurrentProductPriceAndPreservesSnapshot()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, price: 10000m, stock: 10);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 2);

        await UpdateProductAsync(admin, product, price: 12000m);

        var response = await CheckoutAsync(customer);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var order = (await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;

        Assert.Equal(24000m, order.Total);
        var item = Assert.Single(order.Items);
        Assert.Equal(12000m, item.UnitPrice);
        Assert.Equal(24000m, item.LineTotal);

        await UpdateProductAsync(admin, product, price: 15000m, stock: 8);

        var detail = (await customer.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/{order.Id}", JsonOptions))!;

        Assert.Equal(24000m, detail.Total);
        var snapshot = Assert.Single(detail.Items);
        Assert.Equal(12000m, snapshot.UnitPrice);
        Assert.Equal(24000m, snapshot.LineTotal);
    }

    [Fact]
    public async Task Checkout_WithMultipleItems_CalculatesTotalAndDecrementsEachStock()
    {
        var admin = await CreateAdminClientAsync();
        var productA = await CreateProductAsync(admin, price: 1000m, stock: 10);
        var productB = await CreateProductAsync(admin, price: 2500m, stock: 10);
        var customer = await CreateCustomerClientAsync();

        await AddToCartAsync(customer, productA.Id, 2);
        await AddToCartAsync(customer, productB.Id, 3);

        var response = await CheckoutAsync(customer);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var order = (await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;

        Assert.Equal(9500m, order.Total);
        Assert.Equal(2, order.Items.Count);

        var itemA = order.Items.Single(i => i.ProductId == productA.Id);
        Assert.Equal(2000m, itemA.LineTotal);

        var itemB = order.Items.Single(i => i.ProductId == productB.Id);
        Assert.Equal(7500m, itemB.LineTotal);

        Assert.Equal(8, (await GetProductAsync(productA.Slug)).Stock);
        Assert.Equal(7, (await GetProductAsync(productB.Slug)).Stock);
    }

    [Fact]
    public async Task Checkout_Concurrently_WhenStockAllowsOneOrder_SucceedsOnceWithoutOverselling()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, price: 5000m, stock: 1);
        var customerA = await CreateCustomerClientAsync();
        var customerB = await CreateCustomerClientAsync();

        await AddToCartAsync(customerA, product.Id, 1);
        await AddToCartAsync(customerB, product.Id, 1);

        var responses = await Task.WhenAll(CheckoutAsync(customerA), CheckoutAsync(customerB));

        var successes = responses.Count(r => r.StatusCode == HttpStatusCode.Created);
        var conflicts = responses.Count(r => r.StatusCode == HttpStatusCode.Conflict);

        Assert.Equal(1, successes);
        Assert.Equal(1, conflicts);

        var customerAOrders = await GetCustomerOrdersAsync(customerA);
        var customerBOrders = await GetCustomerOrdersAsync(customerB);

        Assert.Equal(1, customerAOrders.TotalCount + customerBOrders.TotalCount);

        var updatedProduct = await GetProductAsync(product.Slug);
        Assert.Equal(0, updatedProduct.Stock);

        var winner = responses[0].StatusCode == HttpStatusCode.Created ? customerA : customerB;
        var loser = winner == customerA ? customerB : customerA;

        var winnerCart = (await winner.GetFromJsonAsync<CartResponse>("/api/cart", JsonOptions))!;
        var loserCart = (await loser.GetFromJsonAsync<CartResponse>("/api/cart", JsonOptions))!;

        Assert.Empty(winnerCart.Items);
        Assert.Equal(1, loserCart.Items.Single().Quantity);
    }

    [Fact]
    public async Task CustomerOrders_AreIsolatedAndPaged()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 10);
        var customerA = await CreateCustomerClientAsync();
        var customerB = await CreateCustomerClientAsync();

        await AddToCartAsync(customerA, product.Id, 1);
        var orderA1 = await CheckoutAndReadAsync(customerA);

        await AddToCartAsync(customerA, product.Id, 1);
        var orderA2 = await CheckoutAndReadAsync(customerA);

        await AddToCartAsync(customerB, product.Id, 2);
        var orderB = await CheckoutAndReadAsync(customerB);

        var page1 = (await customerA.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders?page=1&pageSize=1", JsonOptions))!;
        var page2 = (await customerA.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders?page=2&pageSize=1", JsonOptions))!;

        Assert.Equal(2, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Single(page1.Items);
        Assert.Single(page2.Items);
        Assert.NotEqual(page1.Items[0].Id, page2.Items[0].Id);

        var listedIds = new[] { page1.Items[0].Id, page2.Items[0].Id };
        Assert.Contains(orderA1.Id, listedIds);
        Assert.Contains(orderA2.Id, listedIds);
        Assert.DoesNotContain(orderB.Id, listedIds);

        var customerBOrders = await GetCustomerOrdersAsync(customerB);
        Assert.Equal(1, customerBOrders.TotalCount);
        Assert.Equal(orderB.Id, customerBOrders.Items.Single().Id);
    }

    [Fact]
    public async Task CustomerOrders_WithInvalidPaging_Returns400()
    {
        var customer = await CreateCustomerClientAsync();

        var invalidPage = await customer.GetAsync("/api/orders?page=0");
        var invalidPageSize = await customer.GetAsync("/api/orders?pageSize=101");

        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidPageSize.StatusCode);
    }

    [Fact]
    public async Task CustomerCannotViewOrCancelAnotherCustomersOrder()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 5);
        var customerA = await CreateCustomerClientAsync();
        var customerB = await CreateCustomerClientAsync();

        await AddToCartAsync(customerA, product.Id, 1);
        var order = await CheckoutAndReadAsync(customerA);

        var viewResponse = await customerB.GetAsync($"/api/orders/{order.Id}");
        var cancelResponse = await customerB.PostAsync($"/api/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, viewResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, cancelResponse.StatusCode);

        var detail = (await customerA.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/{order.Id}", JsonOptions))!;
        Assert.Equal(OrderStatus.Pending, detail.Status);
        Assert.Equal(4, (await GetProductAsync(product.Slug)).Stock);

        var customerBOrders = await GetCustomerOrdersAsync(customerB);
        Assert.Equal(0, customerBOrders.TotalCount);
    }

    [Fact]
    public async Task AdminOrders_CanBeListedFilteredAndViewed()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 10);
        var customer = await CreateCustomerClientAsync();

        await AddToCartAsync(customer, product.Id, 1);
        var pendingOrder = await CheckoutAndReadAsync(customer);

        await AddToCartAsync(customer, product.Id, 1);
        var confirmedOrder = await CheckoutAndReadAsync(customer);

        await UpdateOrderStatusAsync(admin, confirmedOrder.Id, OrderStatus.Confirmed);

        var confirmedPage = (await admin.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders/admin?status=Confirmed&pageSize=100", JsonOptions))!;
        Assert.Contains(confirmedPage.Items, o => o.Id == confirmedOrder.Id);
        Assert.DoesNotContain(confirmedPage.Items, o => o.Id == pendingOrder.Id);

        var pendingPage = (await admin.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders/admin?status=Pending&pageSize=100", JsonOptions))!;
        Assert.Contains(pendingPage.Items, o => o.Id == pendingOrder.Id);
        Assert.DoesNotContain(pendingPage.Items, o => o.Id == confirmedOrder.Id);

        var detail = (await admin.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/admin/{confirmedOrder.Id}", JsonOptions))!;
        Assert.Equal(OrderStatus.Confirmed, detail.Status);
        Assert.Single(detail.Items);

        var missing = await admin.GetAsync($"/api/orders/admin/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);

        var invalidPage = await admin.GetAsync("/api/orders/admin?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
    }

    [Fact]
    public async Task AdminCanTransitionOrderThroughFullLifecycle()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 5);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 2);
        var order = await CheckoutAndReadAsync(customer);

        var confirmed = await UpdateOrderStatusAsync(admin, order.Id, OrderStatus.Confirmed);
        var shipped = await UpdateOrderStatusAsync(admin, order.Id, OrderStatus.Shipped);
        var delivered = await UpdateOrderStatusAsync(admin, order.Id, OrderStatus.Delivered);

        Assert.Equal(OrderStatus.Confirmed, confirmed.Status);
        Assert.Equal(OrderStatus.Shipped, shipped.Status);
        Assert.Equal(OrderStatus.Delivered, delivered.Status);

        var cancelResponse = await admin.PutAsJsonAsync(
            $"/api/orders/admin/{order.Id}/status",
            new AdminUpdateOrderStatusRequest(OrderStatus.Cancelled), JsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, cancelResponse.StatusCode);

        var detail = (await admin.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/admin/{order.Id}", JsonOptions))!;
        Assert.Equal(OrderStatus.Delivered, detail.Status);
        Assert.Equal(3, (await GetProductAsync(product.Slug)).Stock);
    }

    [Fact]
    public async Task AdminUpdateStatus_WithDisallowedTransition_Returns409AndKeepsStatus()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 5);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 1);
        var order = await CheckoutAndReadAsync(customer);

        var response = await admin.PutAsJsonAsync(
            $"/api/orders/admin/{order.Id}/status",
            new AdminUpdateOrderStatusRequest(OrderStatus.Shipped), JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        var detail = (await admin.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/admin/{order.Id}", JsonOptions))!;
        Assert.Equal(OrderStatus.Pending, detail.Status);
    }

    [Fact]
    public async Task CustomerCancelPendingOrder_RestoresStockOnceAndRejectsSecondCancel()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 10);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 3);
        var order = await CheckoutAndReadAsync(customer);

        Assert.Equal(7, (await GetProductAsync(product.Slug)).Stock);

        var cancelResponse = await customer.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var cancelled = (await cancelResponse.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(10, (await GetProductAsync(product.Slug)).Stock);

        var secondCancel = await customer.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, secondCancel.StatusCode);
        Assert.Equal(10, (await GetProductAsync(product.Slug)).Stock);
    }

    [Fact]
    public async Task CancellingConfirmedOrder_Returns409AndDoesNotRestoreStock()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 10);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 2);
        var order = await CheckoutAndReadAsync(customer);

        await UpdateOrderStatusAsync(admin, order.Id, OrderStatus.Confirmed);

        var cancelResponse = await customer.PostAsync($"/api/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, cancelResponse.StatusCode);
        Assert.Equal(8, (await GetProductAsync(product.Slug)).Stock);

        var detail = (await customer.GetFromJsonAsync<OrderResponse>(
            $"/api/orders/{order.Id}", JsonOptions))!;
        Assert.Equal(OrderStatus.Confirmed, detail.Status);
    }

    [Fact]
    public async Task AdminCanCancelPendingOrderAndRestoresStockOnce()
    {
        var admin = await CreateAdminClientAsync();
        var product = await CreateProductAsync(admin, stock: 10);
        var customer = await CreateCustomerClientAsync();
        await AddToCartAsync(customer, product.Id, 2);
        var order = await CheckoutAndReadAsync(customer);

        var cancelResponse = await admin.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);

        var cancelled = (await cancelResponse.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;
        Assert.Equal(OrderStatus.Cancelled, cancelled.Status);
        Assert.Equal(10, (await GetProductAsync(product.Slug)).Stock);

        var secondCancel = await admin.PostAsync($"/api/orders/{order.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.Conflict, secondCancel.StatusCode);
        Assert.Equal(10, (await GetProductAsync(product.Slug)).Stock);
    }

    [Fact]
    public async Task OrderEndpoints_EnforceAppropriateRoles()
    {
        await SeedIdentityAsync();

        var admin = await CreateAdminClientAsync();
        var customer = await CreateCustomerClientAsync();
        var orderId = Guid.NewGuid();
        var checkoutBody = CodRequest();

        var anonymousList = await HttpClient.GetAsync("/api/orders");
        var anonymousCheckout = await HttpClient.PostAsJsonAsync("/api/orders", checkoutBody, JsonOptions);
        var anonymousAdminList = await HttpClient.GetAsync("/api/orders/admin");
        var anonymousAdminDetail = await HttpClient.GetAsync($"/api/orders/admin/{orderId}");
        var anonymousStatus = await HttpClient.PutAsJsonAsync(
            $"/api/orders/admin/{orderId}/status",
            new AdminUpdateOrderStatusRequest(OrderStatus.Confirmed), JsonOptions);
        var anonymousCancel = await HttpClient.PostAsync($"/api/orders/{orderId}/cancel", null);

        Assert.Equal(HttpStatusCode.Unauthorized, anonymousList.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousCheckout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousAdminList.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousAdminDetail.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousStatus.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousCancel.StatusCode);

        var adminCustomerList = await admin.GetAsync("/api/orders");
        var adminCheckout = await admin.PostAsJsonAsync("/api/orders", checkoutBody, JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, adminCustomerList.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, adminCheckout.StatusCode);

        var customerAdminList = await customer.GetAsync("/api/orders/admin");
        var customerAdminDetail = await customer.GetAsync($"/api/orders/admin/{orderId}");
        var customerStatus = await customer.PutAsJsonAsync(
            $"/api/orders/admin/{orderId}/status",
            new AdminUpdateOrderStatusRequest(OrderStatus.Confirmed), JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, customerAdminList.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, customerAdminDetail.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, customerStatus.StatusCode);
    }

    private static CheckoutRequest CodRequest() =>
        new("123 Market Street, Damascus", "شارع الماركت 123، دمشق", "+963 9 12345678", null, "CashOnDelivery");

    private static async Task<HttpResponseMessage> CheckoutAsync(HttpClient customer, string paymentMethod = "CashOnDelivery")
    {
        var request = CodRequest() with { PaymentMethod = paymentMethod };

        return await customer.PostAsJsonAsync("/api/orders", request, JsonOptions);
    }

    private static async Task<OrderResponse> CheckoutAndReadAsync(HttpClient customer)
    {
        var response = await CheckoutAsync(customer);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;
    }

    private static async Task AddToCartAsync(HttpClient customer, Guid productId, int quantity)
    {
        var response = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(productId, quantity), JsonOptions);
        response.EnsureSuccessStatusCode();
    }

    private async Task<ProductDetailResponse> CreateProductAsync(
        HttpClient admin, decimal price = 20000m, int stock = 10, bool isActive = true)
    {
        var categoryResponse = await admin.PostAsJsonAsync("/api/categories", new CategoryCreateRequest(
            $"Order Test Cat {Guid.NewGuid():N}", "فئة طلبات", $"order-test-{Guid.NewGuid():N}"), JsonOptions);
        categoryResponse.EnsureSuccessStatusCode();

        var category = (await categoryResponse.Content.ReadFromJsonAsync<CategoryDetailResponse>(JsonOptions))!;

        var productResponse = await admin.PostAsJsonAsync("/api/products", new ProductCreateRequest(
            category.Id, $"Order Product {Guid.NewGuid():N}", "منتج طلب", price, stock, IsActive: isActive), JsonOptions);
        productResponse.EnsureSuccessStatusCode();

        return (await productResponse.Content.ReadFromJsonAsync<ProductDetailResponse>(JsonOptions))!;
    }

    private static async Task<ProductDetailResponse> UpdateProductAsync(
        HttpClient admin, ProductDetailResponse product,
        decimal? price = null, int? stock = null, bool? isActive = null)
    {
        var response = await admin.PutAsJsonAsync($"/api/products/{product.Id}", new ProductUpdateRequest(
            product.CategoryId, product.NameEn, product.NameAr,
            price ?? product.Price, stock ?? product.Stock, isActive ?? product.IsActive), JsonOptions);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ProductDetailResponse>(JsonOptions))!;
    }

    private async Task<ProductDetailResponse> GetProductAsync(string slug)
    {
        var product = await HttpClient.GetFromJsonAsync<ProductDetailResponse>($"/api/products/{slug}", JsonOptions);

        return product ?? throw new InvalidOperationException($"Product '{slug}' was not found.");
    }

    private static async Task<PagedResponse<OrderListItemResponse>> GetCustomerOrdersAsync(HttpClient customer)
    {
        var orders = await customer.GetFromJsonAsync<PagedResponse<OrderListItemResponse>>(
            "/api/orders?pageSize=100", JsonOptions);

        return orders ?? throw new InvalidOperationException("Orders page was not returned.");
    }

    private static async Task<OrderResponse> UpdateOrderStatusAsync(
        HttpClient admin, Guid orderId, OrderStatus status)
    {
        var response = await admin.PutAsJsonAsync(
            $"/api/orders/admin/{orderId}/status",
            new AdminUpdateOrderStatusRequest(status), JsonOptions);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<OrderResponse>(JsonOptions))!;
    }
}
