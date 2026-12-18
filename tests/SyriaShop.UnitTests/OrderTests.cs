using SyriaShop.Domain;

namespace SyriaShop.UnitTests;

public class OrderTests
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private const string ShippingEn = "123 Market Street, Damascus";
    private const string ShippingAr = "شارع المارتون 123، دمشق";
    private const string Phone = "+963 9 12345678";

    private static Order NewOrder(params OrderLine[] items) =>
        Order.CreateForCheckout(CustomerId, items.Length == 0 ? [NewItem(1)] : items,
            ShippingEn, ShippingAr, Phone, null, "CashOnDelivery");

    private static OrderLine NewItem(int quantity, decimal price = 52000m) =>
        new(Guid.NewGuid(), "Vitamin C Serum", "سيروم فيتامين سي", price, quantity);

    [Fact]
    public void CreateForCheckout_SetsStatusToPending()
    {
        var order = NewOrder();

        Assert.Equal(OrderStatus.Pending, order.Status);
        Assert.Equal("CashOnDelivery", order.PaymentMethod);
        Assert.Equal(CustomerId, order.CustomerId);
        Assert.Equal(ShippingEn, order.ShippingAddressEn);
        Assert.Equal(ShippingAr, order.ShippingAddressAr);
        Assert.Equal(Phone, order.Phone);
    }

    [Fact]
    public void CreateForCheckout_WithEmptyCustomer_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Order.CreateForCheckout(Guid.Empty, [NewItem(1)], ShippingEn, ShippingAr, Phone, null, "CashOnDelivery"));
    }

    [Fact]
    public void CreateForCheckout_WithNoItems_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Order.CreateForCheckout(CustomerId, [], ShippingEn, ShippingAr, Phone, null, "CashOnDelivery"));
    }

    [Fact]
    public void CreateForCheckout_WithMissingRequiredText_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => Order.CreateForCheckout(CustomerId, [NewItem(1)], " ", ShippingAr, Phone, null, "CashOnDelivery"));
        Assert.Throws<DomainException>(() => Order.CreateForCheckout(CustomerId, [NewItem(1)], ShippingEn, " ", Phone, null, "CashOnDelivery"));
        Assert.Throws<DomainException>(() => Order.CreateForCheckout(CustomerId, [NewItem(1)], ShippingEn, ShippingAr, " ", null, "CashOnDelivery"));
    }

    [Fact]
    public void TransitionTo_AllowsPendingToConfirmed()
    {
        var order = NewOrder();

        order.TransitionTo(OrderStatus.Confirmed);

        Assert.Equal(OrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public void TransitionTo_AllowsPendingToCancelled()
    {
        var order = NewOrder();

        order.TransitionTo(OrderStatus.Cancelled);

        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }

    [Fact]
    public void TransitionTo_AllowsConfirmedToShipped()
    {
        var order = NewOrder();
        order.TransitionTo(OrderStatus.Confirmed);

        order.TransitionTo(OrderStatus.Shipped);

        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void TransitionTo_AllowsShippedToDelivered()
    {
        var order = NewOrder();
        order.TransitionTo(OrderStatus.Confirmed);
        order.TransitionTo(OrderStatus.Shipped);

        order.TransitionTo(OrderStatus.Delivered);

        Assert.Equal(OrderStatus.Delivered, order.Status);
        Assert.True(order.IsTerminal);
    }

    [Fact]
    public void TransitionTo_UpdatesStatusChangedAt()
    {
        var order = NewOrder();

        order.TransitionTo(OrderStatus.Confirmed);

        Assert.True(order.StatusChangedAt >= order.CreatedAt);
    }

    [Theory]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Pending)]
    [InlineData(OrderStatus.Confirmed, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Pending)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Pending)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Pending)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Confirmed)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Cancelled)]
    public void TransitionTo_DisallowedPairs_ThrowDomainException(OrderStatus from, OrderStatus to)
    {
        var order = NewOrder();
        AdvanceTo(order, from);

        Assert.Throws<DomainException>(() => order.TransitionTo(to));
        Assert.Equal(from, order.Status);
    }

    [Fact]
    public void Cancel_OnlyValidFromPending()
    {
        var pending = NewOrder();

        pending.Cancel();

        Assert.Equal(OrderStatus.Cancelled, pending.Status);
    }

    [Fact]
    public void Cancel_FromConfirmed_ThrowsDomainException()
    {
        var order = NewOrder();
        order.TransitionTo(OrderStatus.Confirmed);

        Assert.Throws<DomainException>(() => order.Cancel());
        Assert.Equal(OrderStatus.Confirmed, order.Status);
    }

    [Fact]
    public void OrderItem_LineTotal_EqualsQuantityTimesUnitPrice()
    {
        var item = OrderItem.Create(Guid.NewGuid(), Guid.NewGuid(), "Serum", "سيروم", 52000m, 3);

        Assert.Equal(156000m, item.LineTotal);
    }

    [Fact]
    public void OrderItem_WithZeroQuantity_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => OrderItem.Create(Guid.NewGuid(), Guid.NewGuid(), "Serum", "سيروم", 52000m, 0));
    }

    [Fact]
    public void OrderItem_WithNegativePrice_ThrowsDomainException()
    {
        Assert.Throws<DomainException>(() => OrderItem.Create(Guid.NewGuid(), Guid.NewGuid(), "Serum", "سيروم", -1m, 1));
    }

    [Fact]
    public void Checkout_ComputesTotalAndOwnsItems()
    {
        var order = NewOrder(NewItem(2, 10.5m), NewItem(3, 4m));
        Assert.Equal(33m, order.Total);
        Assert.All(order.Items, item => Assert.Equal(order.Id, item.OrderId));
        var collection = Assert.IsAssignableFrom<ICollection<OrderItem>>(order.Items);
        Assert.True(collection.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => collection.Clear());
    }

    [Fact]
    public void Checkout_RejectsDuplicateProducts()
    {
        var line = NewItem(1);
        Assert.Throws<DomainException>(() => NewOrder(line, line));
    }

    [Theory]
    [InlineData(500, 30, 1000, 50)]
    [InlineData(499, 29, 999, 49)]
    public void Checkout_TrimsBeforeValidatingAndStoresNormalizedText(int address, int phone, int note, int payment)
    {
        var order = Order.CreateForCheckout(CustomerId, [NewItem(1)],
            "  " + new string('a', address) + "  ", "  " + new string('ب', address) + "  ",
            "  " + new string('1', phone) + "  ", "  " + new string('n', note) + "  ",
            "  " + new string('p', payment) + "  ");
        Assert.Equal(new string('a', address), order.ShippingAddressEn);
        Assert.Equal(new string('ب', address), order.ShippingAddressAr);
        Assert.Equal(new string('1', phone), order.Phone);
        Assert.Equal(new string('n', note), order.Note);
        Assert.Equal(new string('p', payment), order.PaymentMethod);
    }

    [Theory]
    [InlineData(501, 1, 1, 1)]
    [InlineData(1, 31, 1, 1)]
    [InlineData(1, 1, 1001, 1)]
    [InlineData(1, 1, 1, 51)]
    public void Checkout_RejectsNormalizedTextAboveLimits(int address, int phone, int note, int payment)
    {
        Assert.Throws<DomainException>(() => Order.CreateForCheckout(CustomerId, [NewItem(1)],
            " " + new string('a', address) + " ", "address", " " + new string('1', phone) + " ",
            " " + new string('n', note) + " ", " " + new string('p', payment) + " "));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(199)]
    public void OrderItem_TrimsSnapshotBeforeStoring(int length)
    {
        var item = OrderItem.Create(Guid.NewGuid(), Guid.NewGuid(),
            " " + new string('a', length) + " ", " " + new string('ب', length) + " ", 1m, 1);
        Assert.Equal(new string('a', length), item.ProductNameEn);
        Assert.Equal(new string('ب', length), item.ProductNameAr);
    }

    [Fact]
    public void OrderItem_RejectsSnapshotAboveLimit() =>
        Assert.Throws<DomainException>(() => OrderItem.Create(Guid.NewGuid(), Guid.NewGuid(),
            " " + new string('a', 201) + " ", "name", 1m, 1));

    private static void AdvanceTo(Order order, OrderStatus target)
    {
        switch (target)
        {
            case OrderStatus.Pending:
                break;
            case OrderStatus.Confirmed:
                order.TransitionTo(OrderStatus.Confirmed);
                break;
            case OrderStatus.Shipped:
                order.TransitionTo(OrderStatus.Confirmed);
                order.TransitionTo(OrderStatus.Shipped);
                break;
            case OrderStatus.Delivered:
                order.TransitionTo(OrderStatus.Confirmed);
                order.TransitionTo(OrderStatus.Shipped);
                order.TransitionTo(OrderStatus.Delivered);
                break;
            case OrderStatus.Cancelled:
                order.Cancel();
                break;
        }
    }
}
