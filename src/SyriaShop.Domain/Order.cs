namespace SyriaShop.Domain;

public sealed class Order : Entity
{
    private const int ShippingAddressMaxLength = 500;
    private const int PhoneMaxLength = 30;
    private const int NoteMaxLength = 1000;
    private const int PaymentMethodMaxLength = 50;

    private readonly List<OrderItem> _items = [];

    private Order() { }

    private Order(Guid customerId,
        string shippingAddressEn, string shippingAddressAr, string phone, string? note, string paymentMethod)
    {
        CustomerId = customerId;
        Status = OrderStatus.Pending;
        PaymentMethod = paymentMethod;
        ShippingAddressEn = shippingAddressEn;
        ShippingAddressAr = shippingAddressAr;
        Phone = phone;
        Note = note;
        StatusChangedAt = DateTimeOffset.UtcNow;
    }

    public Guid CustomerId { get; private set; }

    public OrderStatus Status { get; private set; }

    public string PaymentMethod { get; private set; } = null!;

    public decimal Total { get; private set; }

    public string ShippingAddressEn { get; private set; } = null!;

    public string ShippingAddressAr { get; private set; } = null!;

    public string Phone { get; private set; } = null!;

    public string? Note { get; private set; }

    public DateTimeOffset StatusChangedAt { get; private set; }

    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public static Order CreateForCheckout(
        Guid customerId,
        IEnumerable<OrderLine> items,
        string shippingAddressEn,
        string shippingAddressAr,
        string phone,
        string? note,
        string paymentMethod)
    {
        if (customerId == Guid.Empty)
        {
            throw new DomainException("Customer id must not be empty.");
        }

        shippingAddressEn = shippingAddressEn?.Trim() ?? string.Empty;
        shippingAddressAr = shippingAddressAr?.Trim() ?? string.Empty;
        phone = phone?.Trim() ?? string.Empty;
        note = note?.Trim();
        paymentMethod = paymentMethod?.Trim() ?? string.Empty;

        TextGuard(shippingAddressEn, nameof(shippingAddressEn), ShippingAddressMaxLength, required: true);
        TextGuard(shippingAddressAr, nameof(shippingAddressAr), ShippingAddressMaxLength, required: true);
        TextGuard(phone, nameof(phone), PhoneMaxLength, required: true);
        TextGuard(note, nameof(note), NoteMaxLength, required: false);
        TextGuard(paymentMethod, nameof(paymentMethod), PaymentMethodMaxLength, required: true);

        var order = new Order(customerId, shippingAddressEn, shippingAddressAr, phone, note, paymentMethod);
        foreach (var line in items)
        {
            order.AddItem(OrderItem.Create(order.Id, line.ProductId, line.ProductNameEn,
                line.ProductNameAr, line.UnitPrice, line.Quantity));
        }

        if (order.Items.Count == 0)
        {
            throw new DomainException("An order must contain at least one item.");
        }

        return order;
    }

    private void AddItem(OrderItem item)
    {
        if (item.OrderId != Id || _items.Any(i => i.ProductId == item.ProductId))
        {
            throw new DomainException("Order items must belong to this order and have unique products.");
        }

        _items.Add(item);
        Total = _items.Sum(i => i.LineTotal);
    }

    public void TransitionTo(OrderStatus target)
    {
        if (!IsAllowedTransition(Status, target))
        {
            throw new DomainException($"Order cannot transition from {Status} to {target}.");
        }

        Status = target;
        StatusChangedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Cancel(string? reason = null)
    {
        if (reason is not null)
        {
            TextGuard(reason.Trim(), nameof(reason), NoteMaxLength, required: false);
        }

        TransitionTo(OrderStatus.Cancelled);
    }

    public bool IsTerminal => Status is OrderStatus.Delivered or OrderStatus.Cancelled;

    private static bool IsAllowedTransition(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        (OrderStatus.Pending, OrderStatus.Confirmed) => true,
        (OrderStatus.Pending, OrderStatus.Cancelled) => true,
        (OrderStatus.Confirmed, OrderStatus.Shipped) => true,
        (OrderStatus.Shipped, OrderStatus.Delivered) => true,
        _ => false
    };

    private static void TextGuard(string? value, string field, int maxLength, bool required)
    {
        if (string.IsNullOrWhiteSpace(value) && required)
        {
            throw new DomainException($"{field} must not be empty.");
        }

        if (value is not null && value.Length > maxLength)
        {
            throw new DomainException($"{field} must be at most {maxLength} characters.");
        }
    }
}
