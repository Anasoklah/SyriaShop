using System.Net;
using System.Text.Json;

namespace SyriaShop.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class OpenApiEndpointsTests(CatalogApiFactory factory) : CatalogTestBase(factory)
{
    [Fact]
    public async Task GetOpenApiDocument_ContainsBearerSecurityScheme()
    {
        var response = await HttpClient.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = document.RootElement;
        var bearer = root.GetProperty("components").GetProperty("securitySchemes").GetProperty("Bearer");
        Assert.Equal("http", bearer.GetProperty("type").GetString());
        Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
        Assert.False(root.TryGetProperty("security", out var global) && global.GetArrayLength() > 0);
    }

    [Theory]
    [InlineData("/api/auth/login", "post", false)]
    [InlineData("/api/auth/register", "post", false)]
    [InlineData("/api/auth/refresh", "post", false)]
    [InlineData("/api/auth/logout", "post", true)]
    [InlineData("/api/products", "get", false)]
    [InlineData("/api/categories", "get", false)]
    [InlineData("/api/cart", "get", true)]
    [InlineData("/api/orders", "post", true)]
    [InlineData("/api/orders/admin", "get", true)]
    [InlineData("/api/products", "post", true)]
    public async Task GetOpenApiDocument_SecurityMatchesEndpoint(string path, string method, bool isProtected)
    {
        using var document = JsonDocument.Parse(await HttpClient.GetStringAsync("/openapi/v1.json"));
        var operation = document.RootElement.GetProperty("paths").GetProperty(path).GetProperty(method);
        var hasSecurity = operation.TryGetProperty("security", out var security) && security.GetArrayLength() > 0;
        Assert.Equal(isProtected, hasSecurity);
        if (isProtected)
        {
            Assert.Equal(0, security[0].GetProperty("Bearer").GetArrayLength());
        }
    }
}
