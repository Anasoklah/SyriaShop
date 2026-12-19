using DotNet.Testcontainers.Configurations;
using Microsoft.EntityFrameworkCore;
using SyriaShop.Api;
using SyriaShop.Infrastructure;
using Testcontainers.MsSql;

namespace SyriaShop.IntegrationTests;

public static class TestDatabase
{
    public const string Image = "mcr.microsoft.com/mssql/server:2022-CU14-ubuntu-22.04";
    public const string DatabaseName = "SyriaShopIntegrationTests";

    private static readonly string DisabledEnvFilePath =
        Path.Combine(Path.GetTempPath(), "syriashop-integration-tests-disabled.env");

    private static readonly MsSqlContainer Container = new MsSqlBuilder(Image)
        .WithDatabase(DatabaseName)
        .Build();

    private static readonly Lazy<Task<string>> Initialization =
        new(InitializeAsync, LazyThreadSafetyMode.ExecutionAndPublication);

    private static string? _connectionString;

    static TestDatabase()
    {
        TestcontainersSettings.WaitStrategyTimeout = TimeSpan.FromMinutes(3);
        Environment.SetEnvironmentVariable(EnvFileLocator.OverrideVariable, DisabledEnvFilePath);
    }

    public static string ConnectionString =>
        _connectionString
        ?? throw new InvalidOperationException("The integration test SQL Server container has not been initialized.");

    public static async Task<string> EnsureInitializedAsync()
    {
        var connectionString = await Initialization.Value;
        _connectionString = connectionString;

        return connectionString;
    }

    public static async Task DisposeAsync()
    {
        if (!Initialization.IsValueCreated)
        {
            return;
        }

        try
        {
            await Initialization.Value;
        }
        catch (InvalidOperationException exception)
        {
            Console.Error.WriteLine($"Skipping test SQL Server container disposal: {exception.Message}");
            return;
        }

        await Container.DisposeAsync();
    }

    private static async Task<string> InitializeAsync()
    {
        try
        {
            await Container.StartAsync();
        }
        catch (Exception exception)
        {
            throw new InvalidOperationException(
                "Unable to start the SQL Server test container. Ensure Docker is running. " +
                "The first run downloads the SQL Server image (about 1.5 GB).", exception);
        }

        var connectionString = Container.GetConnectionString();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer(connectionString)
            .Options;

        await using var context = new AppDbContext(options);
        await context.Database.MigrateAsync();

        return connectionString;
    }
}
