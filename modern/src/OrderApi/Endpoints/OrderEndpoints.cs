using FluentValidation;
using OrderApi.Models;
using OrderApi.Services;

namespace OrderApi.Endpoints;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders").WithTags("Orders");

        group.MapPost("/", CreateOrder)
             .WithName("CreateOrder")
             .Produces<CreateOrderResponse>(StatusCodes.Status201Created)
             .ProducesValidationProblem();

        group.MapGet("/{id:guid}", GetOrder)
             .WithName("GetOrder")
             .Produces<OrderDto>()
             .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/", ListOrders)
             .WithName("ListOrders")
             .Produces<IReadOnlyList<OrderDto>>();

        return app;
    }

    private static async Task<IResult> CreateOrder(
        CreateOrderRequest request,
        IValidator<CreateOrderRequest> validator,
        IOrderService orderService,
        CancellationToken ct)
    {
        var validation = await validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
            return Results.ValidationProblem(validation.ToDictionary());

        var order = await orderService.CreateAsync(request, ct);
        return Results.Created($"/api/orders/{order.Id}",
            new CreateOrderResponse(order.Id, order.CustomerEmail, order.CreatedAt, order.TotalAmount));
    }

    private static async Task<IResult> GetOrder(
        Guid id,
        IOrderService orderService,
        CancellationToken ct)
    {
        var order = await orderService.GetAsync(id, ct);
        return order is null ? Results.NotFound() : Results.Ok(order);
    }

    private static async Task<IResult> ListOrders(
        IOrderService orderService,
        CancellationToken ct,
        int limit = 50)
    {
        if (limit is < 1 or > 200)
            return Results.BadRequest("Limit must be between 1 and 200");

        var orders = await orderService.ListRecentAsync(limit, ct);
        return Results.Ok(orders);
    }
}

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/health", () => Results.Ok(new { status = "ok", timestamp = DateTime.UtcNow }))
           .WithTags("Health");
        return app;
    }
}
