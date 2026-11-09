using SyriaShop.Domain;

namespace SyriaShop.UnitTests;

public class CartTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();
    private const string NameEn = "Vitamin C Serum";
    private const string NameAr = "سيروم فيتامين سي";
    private const decimal Price = 52000m;

    [Fact]
    public void Create_WithValidOwner_StoresOwnerId()
    {
        var cart = Cart.Create(OwnerId);

        Assert.Equal(OwnerId, cart.OwnerId);
        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Total);
    }

    [Fact]
    public void Create_WithEmptyOwner_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Cart.Create(Guid.Empty));
    }

    [Fact]
    public void AddOrUpdateItem_NewProduct_CreatesItemWithQuantity()
    {
        var cart = Cart.Create(OwnerId);

        var item = cart.AddOrUpdateItem(ProductId, 3, NameEn, NameAr, Price);

        Assert.Equal(1, cart.Items.Count);
        Assert.Equal(3, item.Quantity);
        Assert.Equal(ProductId, item.ProductId);
        Assert.Equal(156_000m, cart.Total);
    }

    [Fact]
    public void AddOrUpdateItem_ExistingProduct_MergesByProductId()
    {
        var cart = Cart.Create(OwnerId);

        cart.AddOrUpdateItem(ProductId, 2, NameEn, NameAr, Price);
        var item = cart.AddOrUpdateItem(ProductId, 5, NameEn, NameAr, Price);

        Assert.Single(cart.Items);
        Assert.Equal(5, item.Quantity);
        Assert.Equal(260_000m, cart.Total);
    }

    [Fact]
    public void AddOrUpdateItem_UpdatesStalePriceSnapshot()
    {
        var cart = Cart.Create(OwnerId);

        cart.AddOrUpdateItem(ProductId, 1, NameEn, NameAr, Price);
        var item = cart.AddOrUpdateItem(ProductId, 1, NameEn, NameAr, Price + 1000m);

        Assert.Equal(Price + 1000m, item.UnitPrice);
        Assert.Equal(Price + 1000m, item.LineTotal);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    [InlineData(-1)]
    public void AddOrUpdateItem_WithQuantityOutOfBounds_ThrowsDomainException(int quantity)
    {
        var cart = Cart.Create(OwnerId);

        Assert.Throws<DomainException>(() => cart.AddOrUpdateItem(ProductId, quantity, NameEn, NameAr, Price));
    }

    [Fact]
    public void AddOrUpdateItem_WithBoundaryQuantities_Succeeds()
    {
        var cart = Cart.Create(OwnerId);

        cart.AddOrUpdateItem(ProductId, 1, NameEn, NameAr, Price);
        var item = cart.AddOrUpdateItem(ProductId, 50, NameEn, NameAr, Price);

        Assert.Equal(50, item.Quantity);
    }

    [Fact]
    public void UpdateItemQuantity_ChangesQuantity()
    {
        var cart = Cart.Create(OwnerId);
        var item = cart.AddOrUpdateItem(ProductId, 2, NameEn, NameAr, Price);

        cart.UpdateItemQuantity(item.Id, 7);

        Assert.Equal(7, item.Quantity);
        Assert.Equal(7 * Price, cart.Total);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(51)]
    public void UpdateItemQuantity_WithQuantityOutOfBounds_ThrowsDomainException(int quantity)
    {
        var cart = Cart.Create(OwnerId);
        var item = cart.AddOrUpdateItem(ProductId, 2, NameEn, NameAr, Price);

        Assert.Throws<DomainException>(() => cart.UpdateItemQuantity(item.Id, quantity));
    }

    [Fact]
    public void UpdateItemQuantity_UnknownItem_ThrowsDomainException()
    {
        var cart = Cart.Create(OwnerId);

        Assert.Throws<DomainException>(() => cart.UpdateItemQuantity(Guid.NewGuid(), 2));
    }

    [Fact]
    public void RemoveItem_RemovesItemFromCart()
    {
        var cart = Cart.Create(OwnerId);
        var item = cart.AddOrUpdateItem(ProductId, 2, NameEn, NameAr, Price);

        cart.RemoveItem(item.Id);

        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Total);
    }

    [Fact]
    public void RemoveItem_UnknownItem_IsNoOp()
    {
        var cart = Cart.Create(OwnerId);
        cart.AddOrUpdateItem(ProductId, 2, NameEn, NameAr, Price);

        cart.RemoveItem(Guid.NewGuid());

        Assert.Single(cart.Items);
    }

    [Fact]
    public void Clear_RemovesAllItems()
    {
        var cart = Cart.Create(OwnerId);
        cart.AddOrUpdateItem(ProductId, 2, NameEn, NameAr, Price);
        cart.AddOrUpdateItem(Guid.NewGuid(), 1, "Other", "آخر", 100m);

        cart.Clear();

        Assert.Empty(cart.Items);
        Assert.Equal(0m, cart.Total);
    }

    [Fact]
    public void Total_SumsLineTotalsOfAllItems()
    {
        var cart = Cart.Create(OwnerId);
        cart.AddOrUpdateItem(ProductId, 3, NameEn, NameAr, Price);
        cart.AddOrUpdateItem(Guid.NewGuid(), 2, "Other", "آخر", 1000m);

        Assert.Equal(3 * Price + 2000m, cart.Total);
    }
}
