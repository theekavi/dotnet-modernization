using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderApi.Models;
using OrderApi.Repositories;

namespace OrderApi.Tests.Integration;

public class OrderEndpointsTests : IClassFixture<TestApiFactory>
{
    private readonly HttpClient _client;

    public OrderEndpointsTests(TestApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreateOrder_WithValidPayload_Returns201()
    {
        var request = new CreateOrderRequest("buyer@example.com", new List<OrderItemRequest>
        {
            new("SKU-1", 2, 25m),
        });

        var response = await _client.PostAsJsonAsync("/api/orders", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var body = await response.Content.ReadFromJsonAsync<CreateOrderResponse>();
        body!.CustomerEmail.Should().Be("buyer@example.com");
        body.TotalAmount.Should().Be(50m);
        body.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task CreateOrder_WithMissingEmail_ReturnsValidationProblem()
    {
        var request = new CreateOrderRequest("", new List<OrderItemRequest>
        {
            new("SKU-1", 1, 10m),
        });

        var response = await _client.PostAsJsonAsync("/api/orders", request);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateOrder_WithNoItems_ReturnsValidationProblem()
    {
        var request = new CreateOrderRequest("buyer@example.com", new List<OrderItemRequest>());

        var response = await _client.PostAsJsonAsync("/api/orders", request);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetOrder_WithUnknownId_Returns404()
    {
        var response = await _client.GetAsync($"/api/orders/{Guid.NewGuid()}");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        var response = await _client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

public class TestApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Replace any registered DbContext with a fresh in-memory one per test class
            var existing = services.SingleOrDefault(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
            if (existing is not null) services.Remove(existing);

            services.AddDbContext<AppDbContext>(opts =>
                opts.UseInMemoryDatabase($"orders-test-{Guid.NewGuid()}"));
        });
    }
}
