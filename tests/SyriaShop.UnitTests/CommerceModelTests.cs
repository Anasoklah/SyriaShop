using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using SyriaShop.Domain;
using SyriaShop.Infrastructure;
using SyriaShop.Infrastructure.Migrations;

namespace SyriaShop.UnitTests;

public sealed class CommerceModelTests
{
    [Fact]
    public void OrderAndProductWrites_CompareOriginalStatusAndStock()
    {
        // Model inspection only: no connection is opened.
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=invalid.example;Database=ModelOnly;Integrated Security=true;TrustServerCertificate=true")
            .Options);
        var order = context.Model.FindEntityType(typeof(Order));
        var product = context.Model.FindEntityType(typeof(Product));
        Assert.NotNull(order);
        Assert.NotNull(product);
        Assert.True(order.FindProperty(nameof(Order.Status))?.IsConcurrencyToken);
        Assert.True(product.FindProperty(nameof(Product.Stock))?.IsConcurrencyToken);
        Assert.Equal("_items", order.FindNavigation(nameof(Order.Items))?.FieldInfo?.Name);
    }

    [Fact]
    public void DifferentialMigration_OnlyCreatesOrderTablesAndPreservesExistingCartSchema()
    {
        var migration = new AddOrdersFromExistingCart();
        var tables = migration.UpOperations.OfType<CreateTableOperation>().Select(t => t.Name).Order().ToArray();
        Assert.Equal(new[] { "OrderItems", "Orders" }, tables);
        Assert.DoesNotContain(migration.UpOperations, operation => operation is DropTableOperation);
        Assert.DoesNotContain(migration.UpOperations, operation => operation is AddCheckConstraintOperation { Table: "CartItems" });
        Assert.Contains(migration.UpOperations.OfType<CreateTableOperation>().Single(t => t.Name == "OrderItems").CheckConstraints,
            constraint => constraint.Name == "CK_OrderItems_Quantity");
        Assert.Equal(new[] { "OrderItems", "Orders" }, migration.DownOperations.OfType<DropTableOperation>().Select(t => t.Name).Order());
    }

    [Fact]
    public void HistoricalMigration_KeepsItsCartTablesAndHasValidTargetModel()
    {
        var migration = new AddCartsAndCartItems();
        Assert.Equal(new[] { "CartItems", "Carts" }, migration.UpOperations.OfType<CreateTableOperation>().Select(t => t.Name).Order());
        Assert.NotNull(migration.TargetModel.FindEntityType("SyriaShop.Domain.Cart"));
        Assert.NotNull(migration.TargetModel.FindEntityType("SyriaShop.Domain.CartItem"));
        Assert.Null(migration.TargetModel.FindEntityType("SyriaShop.Domain.Order"));
    }
}
