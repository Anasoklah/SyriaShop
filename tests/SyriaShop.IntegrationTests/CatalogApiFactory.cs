using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace SyriaShop.IntegrationTests;

public sealed class CatalogApiFactory : WebApplicationFactory<Program>
{
    public const string Issuer = "SyriaShopTests";
    public const string Audience = "SyriaShopTestsApi";
    public const string SeedAdminEmail = "admin@syriashop.test";
    public const string SeedAdminPassword = "Admin#2026$Test!";
    public const string SeedCustomerEmail = "customer@syriashop.test";
    public const string SeedCustomerPassword = "Customer#2026$Test!";

    public TestClock Clock { get; } = new();

    public CatalogApiFactory()
    {
        Environment.SetEnvironmentVariable("ConnectionStrings__Default", TestDatabase.ConnectionString);
        Environment.SetEnvironmentVariable("Auth__Issuer", Issuer);
        Environment.SetEnvironmentVariable("Auth__Audience", Audience);
        Environment.SetEnvironmentVariable("Auth__SigningKey", Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
        Environment.SetEnvironmentVariable("Auth__SeedAdminEmail", SeedAdminEmail);
        Environment.SetEnvironmentVariable("Auth__SeedAdminPassword", SeedAdminPassword);
        Environment.SetEnvironmentVariable("Auth__SeedCustomerEmail", SeedCustomerEmail);
        Environment.SetEnvironmentVariable("Auth__SeedCustomerPassword", SeedCustomerPassword);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureTestServices(services =>
        {
            var timeProviderRegistration = services.Single(service =>
                service.ServiceType == typeof(TimeProvider));

            services.Remove(timeProviderRegistration);
            services.AddSingleton<TimeProvider>(Clock);
        });
    }
}
