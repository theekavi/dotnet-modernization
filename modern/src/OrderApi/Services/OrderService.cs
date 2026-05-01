using OrderApi.Models;
using OrderApi.Repositories;

namespace OrderApi.Services;

public interface IOrderService
{
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct);
    Task<OrderDto?> GetAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<OrderDto>> ListRecentAsync(int limit, CancellationToken ct);
}

public sealed class OrderService(
    IOrderRepository orders,
    IEmailNotifier emails,
    ILogger<OrderService> log) : IOrderService
{
    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken ct)
    {
        var order = Order.Create(request.CustomerEmail, request.Items);

        await orders.AddAsync(order, ct);
        await emails.SendOrderConfirmationAsync(order, ct);

        log.LogInformation("Order {OrderId} created for {Email} totalling {Total:C}",
            order.Id, order.CustomerEmail, order.TotalAmount);

        return OrderDto.From(order);
    }

    public async Task<OrderDto?> GetAsync(Guid id, CancellationToken ct)
    {
        var order = await orders.GetByIdAsync(id, ct);
        return order is null ? null : OrderDto.From(order);
    }

    public async Task<IReadOnlyList<OrderDto>> ListRecentAsync(int limit, CancellationToken ct)
    {
        var list = await orders.ListRecentAsync(limit, ct);
        return list.Select(OrderDto.From).ToList();
    }
}
