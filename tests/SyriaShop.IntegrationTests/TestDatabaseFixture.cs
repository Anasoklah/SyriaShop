namespace SyriaShop.IntegrationTests;

public sealed class TestDatabaseFixture : IAsyncLifetime
{
    public Task InitializeAsync() => TestDatabase.EnsureInitializedAsync();

    public Task DisposeAsync() => TestDatabase.DisposeAsync();
}
