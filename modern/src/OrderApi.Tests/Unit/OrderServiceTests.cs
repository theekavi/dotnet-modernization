using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using OrderApi.Models;
using OrderApi.Repositories;
using OrderApi.Services;

namespace OrderApi.Tests.Unit;

public class OrderServiceTests
{
    [Fact]
    public async Task CreateAsync_PersistsOrderAndSendsEmail()
    {
        var repo = new Mock<IOrderRepository>();
        var emails = new Mock<IEmailNotifier>();

        var service = new OrderService(
            repo.Object,
            emails.Object,
            NullLogger<OrderService>.Instance);

        var request = new CreateOrderRequest("buyer@example.com", new List<OrderItemRequest>
        {
            new("SKU-1", 2, 25m),
        });

        var dto = await service.CreateAsync(request, CancellationToken.None);

        dto.CustomerEmail.Should().Be("buyer@example.com");
        dto.TotalAmount.Should().Be(50m);
        dto.Status.Should().Be("Pending");

        repo.Verify(r => r.AddAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Once);
        emails.Verify(e => e.SendOrderConfirmationAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithInvalidEmail_PropagatesException()
    {
        var service = new OrderService(
            Mock.Of<IOrderRepository>(),
            Mock.Of<IEmailNotifier>(),
            NullLogger<OrderService>.Instance);

        var request = new CreateOrderRequest("", new List<OrderItemRequest>
        {
            new("SKU-1", 1, 10m),
        });

        var act = async () => await service.CreateAsync(request, CancellationToken.None);
        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetAsync_WithUnknownId_ReturnsNull()
    {
        var repo = new Mock<IOrderRepository>();
        repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Order?)null);

        var service = new OrderService(
            repo.Object,
            Mock.Of<IEmailNotifier>(),
            NullLogger<OrderService>.Instance);

        var dto = await service.GetAsync(Guid.NewGuid(), CancellationToken.None);
        dto.Should().BeNull();
    }
}
