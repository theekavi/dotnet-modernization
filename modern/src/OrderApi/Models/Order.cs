namespace OrderApi.Models;

/// <summary>
/// Domain entity. Construction goes through factory method so invariants are enforced.
/// EF Core fills it via the parameterless constructor + property setters via reflection.
/// </summary>
public sealed class Order
{
    public Guid Id { get; private set; }
    public string CustomerEmail { get; private set; } = default!;
    public DateTime CreatedAt { get; private set; }
    public OrderStatus Status { get; private set; }

    private readonly List<OrderItem> _items = new();
    public IReadOnlyList<OrderItem> Items => _items.AsReadOnly();

    public decimal TotalAmount => _items.Sum(i => i.UnitPrice * i.Quantity);

    // EF Core constructor
    private Order() { }

    public static Order Create(string customerEmail, IEnumerable<OrderItemRequest> items)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
            throw new ArgumentException("Customer email is required", nameof(customerEmail));

        var itemList = items?.ToList() ?? throw new ArgumentNullException(nameof(items));
        if (itemList.Count == 0)
            throw new ArgumentException("Order must have at least one item", nameof(items));

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerEmail = customerEmail.Trim().ToLowerInvariant(),
            CreatedAt = DateTime.UtcNow,
            Status = OrderStatus.Pending,
        };

        foreach (var i in itemList)
            order._items.Add(new OrderItem(order.Id, i.Sku, i.Quantity, i.UnitPrice));

        return order;
    }

    public void MarkAsConfirmed()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException($"Cannot confirm order in {Status} state");
        Status = OrderStatus.Confirmed;
    }
}

public sealed class OrderItem
{
    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public string Sku { get; private set; } = default!;
    public int Quantity { get; private set; }
    public decimal UnitPrice { get; private set; }

    private OrderItem() { } // EF Core

    public OrderItem(Guid orderId, string sku, int quantity, decimal unitPrice)
    {
        if (string.IsNullOrWhiteSpace(sku))
            throw new ArgumentException("SKU required", nameof(sku));
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive");
        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Price must be non-negative");

        Id = Guid.NewGuid();
        OrderId = orderId;
        Sku = sku;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }
}

public enum OrderStatus
{
    Pending,
    Confirmed,
    Shipped,
    Cancelled,
}

// --- Request/response DTOs (records — immutable, value equality) ---

public sealed record CreateOrderRequest(string CustomerEmail, List<OrderItemRequest> Items);
public sealed record OrderItemRequest(string Sku, int Quantity, decimal UnitPrice);

public sealed record CreateOrderResponse(Guid Id, string CustomerEmail, DateTime CreatedAt, decimal TotalAmount);

public sealed record OrderDto(
    Guid Id,
    string CustomerEmail,
    DateTime CreatedAt,
    string Status,
    decimal TotalAmount,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto From(Order order) => new(
        order.Id,
        order.CustomerEmail,
        order.CreatedAt,
        order.Status.ToString(),
        order.TotalAmount,
        order.Items.Select(OrderItemDto.From).ToList()
    );
}

public sealed record OrderItemDto(string Sku, int Quantity, decimal UnitPrice)
{
    public static OrderItemDto From(OrderItem i) => new(i.Sku, i.Quantity, i.UnitPrice);
}
