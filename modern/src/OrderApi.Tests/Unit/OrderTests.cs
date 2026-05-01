using FluentAssertions;
using OrderApi.Models;

namespace OrderApi.Tests.Unit;

public class OrderTests
{
    [Fact]
    public void Create_WithValidInput_ProducesPendingOrder()
    {
        var order = Order.Create("buyer@example.com", new[]
        {
            new OrderItemRequest("SKU-1", 2, 19.99m),
            new OrderItemRequest("SKU-2", 1, 50m),
        });

        order.Status.Should().Be(OrderStatus.Pending);
        order.CustomerEmail.Should().Be("buyer@example.com");
        order.Items.Should().HaveCount(2);
        order.TotalAmount.Should().Be(89.98m);
        order.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void Create_NormalizesEmailToLowercase()
    {
        var order = Order.Create("BUYER@Example.COM", new[]
        {
            new OrderItemRequest("SKU-1", 1, 10m),
        });

        order.CustomerEmail.Should().Be("buyer@example.com");
    }

    [Fact]
    public void Create_WithEmptyEmail_Throws()
    {
        var act = () => Order.Create(" ", new[]
        {
            new OrderItemRequest("SKU-1", 1, 10m),
        });

        act.Should().Throw<ArgumentException>().WithMessage("*email*");
    }

    [Fact]
    public void Create_WithNoItems_Throws()
    {
        var act = () => Order.Create("buyer@example.com", Array.Empty<OrderItemRequest>());

        act.Should().Throw<ArgumentException>().WithMessage("*at least one item*");
    }

    [Fact]
    public void OrderItem_WithZeroQuantity_Throws()
    {
        var act = () => new OrderItem(Guid.NewGuid(), "SKU-1", 0, 10m);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void OrderItem_WithNegativePrice_Throws()
    {
        var act = () => new OrderItem(Guid.NewGuid(), "SKU-1", 1, -5m);
        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void MarkAsConfirmed_FromPending_Succeeds()
    {
        var order = Order.Create("buyer@example.com", new[]
        {
            new OrderItemRequest("SKU-1", 1, 10m),
        });

        order.MarkAsConfirmed();
        order.Status.Should().Be(OrderStatus.Confirmed);
    }

    [Fact]
    public void MarkAsConfirmed_Twice_Throws()
    {
        var order = Order.Create("buyer@example.com", new[]
        {
            new OrderItemRequest("SKU-1", 1, 10m),
        });

        order.MarkAsConfirmed();
        var act = () => order.MarkAsConfirmed();
        act.Should().Throw<InvalidOperationException>();
    }
}
