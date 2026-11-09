using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using SyriaShop.Application.Cart;
using SyriaShop.Application.Catalog;
using SyriaShop.Application.Identity;

namespace SyriaShop.IntegrationTests;

public sealed class CartEndpointsTests(CatalogApiFactory factory) : CatalogTestBase(factory)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task GetCart_NewCustomer_ReturnsEmptyCart()
    {
        var customer = await CreateCustomerClientAsync();

        var response = await customer.GetAsync("/api/cart");

        response.EnsureSuccessStatusCode();

        var cart = (await response.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;

        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Total);
    }

    [Fact]
    public async Task AddItem_ToCart_MergesByProductAndSnapshotsPrice()
    {
        var customer = await CreateCustomerClientAsync();
        var product = await GetSeededProductAsync();

        var unknownProductResponse = await customer.PostAsJsonAsync("/api/cart", new AddToCartRequest(
            Guid.NewGuid(), 2), JsonOptions);
        Assert.Equal(HttpStatusCode.NotFound, unknownProductResponse.StatusCode);

        var addResponse = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(product.Id, 2), JsonOptions);

        addResponse.EnsureSuccessStatusCode();

        var cart = (await addResponse.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;

        Assert.Single(cart.Items);
        Assert.Equal(product.NameEn, cart.Items[0].ProductNameEn);
        Assert.Equal(product.Price, cart.Items[0].UnitPrice);
        Assert.Equal(2, cart.Items[0].Quantity);
        Assert.Equal(2 * product.Price, cart.Total);

        var mergeResponse = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(product.Id, 3), JsonOptions);
        mergeResponse.EnsureSuccessStatusCode();

        var merged = (await mergeResponse.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;

        Assert.Single(merged.Items);
        Assert.Equal(3, merged.Items[0].Quantity);
        Assert.Equal(3 * product.Price, merged.Total);
    }

    [Fact]
    public async Task AddItem_WithInactiveProduct_Returns409()
    {
        var adminClient = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(adminClient);

        var createResponse = await adminClient.PostAsJsonAsync("/api/products", new ProductCreateRequest(
            category.Id, "Inactive", "غير نشط", Price: 1000m, Stock: 5, IsActive: false), JsonOptions);

        createResponse.EnsureSuccessStatusCode();

        var created = (await createResponse.Content.ReadFromJsonAsync<ProductDetailResponse>(JsonOptions))!;

        var customer = await CreateCustomerClientAsync();

        var response = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(created.Id, 1), JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task AddItem_WithZeroStockProduct_Returns409()
    {
        var adminClient = await CreateAdminClientAsync();
        var category = await CreateCategoryAsync(adminClient);

        var createResponse = await adminClient.PostAsJsonAsync("/api/products", new ProductCreateRequest(
            category.Id, "Out Of Stock", "غير متوفر", Price: 1000m, Stock: 0), JsonOptions);
        createResponse.EnsureSuccessStatusCode();

        var created = (await createResponse.Content.ReadFromJsonAsync<ProductDetailResponse>(JsonOptions))!;

        var customer = await CreateCustomerClientAsync();

        var response = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(created.Id, 1), JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task UpdateItemQuantity_ChangesQuantityInCart()
    {
        var customer = await CreateCustomerClientAsync();
        var product = await GetSeededProductAsync();

        var addResponse = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(product.Id, 2), JsonOptions);
        addResponse.EnsureSuccessStatusCode();

        var cart = (await addResponse.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;
        var itemId = cart.Items[0].ItemId;

        var updateResponse = await customer.PatchAsJsonAsync(
            $"/api/cart/items/{itemId}", new UpdateCartItemRequest(5), JsonOptions);

        updateResponse.EnsureSuccessStatusCode();

        var updated = (await updateResponse.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;

        Assert.Equal(5, updated.Items[0].Quantity);
        Assert.Equal(5 * product.Price, updated.Total);
    }

    [Fact]
    public async Task UpdateItemQuantity_UnknownItem_Returns404()
    {
        var customer = await CreateCustomerClientAsync();

        var response = await customer.PatchAsJsonAsync(
            $"/api/cart/items/{Guid.NewGuid()}", new UpdateCartItemRequest(5), JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RemoveItem_RemovesItemFromCart()
    {
        var customer = await CreateCustomerClientAsync();
        var product = await GetSeededProductAsync();

        var addResponse = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(product.Id, 2), JsonOptions);
        addResponse.EnsureSuccessStatusCode();

        var cart = (await addResponse.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;
        var itemId = cart.Items[0].ItemId;

        var removeResponse = await customer.DeleteAsync($"/api/cart/items/{itemId}");

        Assert.Equal(HttpStatusCode.NoContent, removeResponse.StatusCode);

        var getResponse = await customer.GetAsync("/api/cart");
        getResponse.EnsureSuccessStatusCode();

        var after = (await getResponse.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;

        Assert.Empty(after.Items);
    }

    [Fact]
    public async Task RemoveItem_UnknownItem_Returns404()
    {
        var customer = await CreateCustomerClientAsync();

        var response = await customer.DeleteAsync($"/api/cart/items/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ClearCart_RemovesAllItems()
    {
        var customer = await CreateCustomerClientAsync();
        var product = await GetSeededProductAsync();

        var addResponse = await customer.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(product.Id, 2), JsonOptions);
        addResponse.EnsureSuccessStatusCode();

        var clearResponse = await customer.DeleteAsync("/api/cart");

        Assert.Equal(HttpStatusCode.NoContent, clearResponse.StatusCode);

        var getResponse = await customer.GetAsync("/api/cart");
        getResponse.EnsureSuccessStatusCode();

        var after = (await getResponse.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;

        Assert.Empty(after.Items);
    }

    [Fact]
    public async Task Carts_AreIsolatedPerCustomer()
    {
        var customerA = await CreateCustomerClientAsync();
        var customerB = await CreateCustomerClientAsync();
        var product = await GetSeededProductAsync();

        var addResponse = await customerA.PostAsJsonAsync("/api/cart",
            new AddToCartRequest(product.Id, 2), JsonOptions);
        addResponse.EnsureSuccessStatusCode();

        var cartB = await customerB.GetAsync("/api/cart");
        cartB.EnsureSuccessStatusCode();

        var body = (await cartB.Content.ReadFromJsonAsync<CartResponse>(JsonOptions))!;

        Assert.Empty(body.Items);
    }

    [Fact]
    public async Task CartEndpoints_RequireCustomerRole()
    {
        await SeedIdentityAsync();
        var adminCredentials = await GetAdminCredentialsAsync();
        var adminToken = await LoginAsync(HttpClient, adminCredentials.Email, adminCredentials.Password);

        using var adminRequest = new HttpRequestMessage(HttpMethod.Get, "/api/cart");
        adminRequest.Headers.Authorization = new("Bearer", adminToken);

        var adminResponse = await HttpClient.SendAsync(adminRequest);

        Assert.Equal(HttpStatusCode.Forbidden, adminResponse.StatusCode);

        var anonymousResponse = await HttpClient.GetAsync("/api/cart");

        Assert.Equal(HttpStatusCode.Unauthorized, anonymousResponse.StatusCode);
    }

    private async Task<ProductDetailResponse> GetSeededProductAsync()
    {
        var response = await HttpClient.GetFromJsonAsync<ProductDetailResponse>("/api/products/vitamin-c-serum", JsonOptions);

        return response ?? throw new InvalidOperationException("Seeded product 'vitamin-c-serum' was not found.");
    }

    private async Task<CategoryDetailResponse> CreateCategoryAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync("/api/categories", new CategoryCreateRequest(
            $"Cart Test Cat {Guid.NewGuid():N}", "فئة سلة", $"cart-test-{Guid.NewGuid():N}"), JsonOptions);

        return (await response.Content.ReadFromJsonAsync<CategoryDetailResponse>(JsonOptions))!;
    }
}
