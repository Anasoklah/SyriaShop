using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SyriaShop.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class TestDatabaseTests(CatalogApiFactory factory) : CatalogTestBase(factory)
{
    [Fact]
    public void Host_UsesIsolatedContainerDatabaseAndTestSeeds()
    {
        var configuration = Factory.Services.GetRequiredService<IConfiguration>();
        var connection = new SqlConnectionStringBuilder(configuration.GetConnectionString("Default"));

        Assert.Equal(TestDatabase.DatabaseName, connection.InitialCatalog);
        Assert.Equal(CatalogApiFactory.SeedAdminEmail, configuration["Auth:SeedAdminEmail"]);
        Assert.Equal(CatalogApiFactory.Issuer, configuration["Auth:Issuer"]);
    }
}
