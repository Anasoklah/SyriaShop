namespace SyriaShop.IntegrationTests;

[CollectionDefinition(Name)]
public sealed class IntegrationTestCollection : ICollectionFixture<TestDatabaseFixture>
{
    public const string Name = "Integration";
}
