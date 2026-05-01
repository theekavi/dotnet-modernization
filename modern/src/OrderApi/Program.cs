using FluentValidation;
using Microsoft.EntityFrameworkCore;
using OrderApi.Endpoints;
using OrderApi.Middleware;
using OrderApi.Repositories;
using OrderApi.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// --- Logging ---
builder.Host.UseSerilog((ctx, lc) => lc
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

// --- Database ---
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? "Host=localhost;Database=orders;Username=app;Password=app";

builder.Services.AddDbContext<AppDbContext>(opts =>
{
    if (builder.Environment.IsEnvironment("Testing"))
        opts.UseInMemoryDatabase("orders-test");
    else
        opts.UseNpgsql(connectionString);
});

// --- DI ---
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IEmailNotifier, ConsoleEmailNotifier>(); // swap with real impl in prod
builder.Services.AddValidatorsFromAssemblyContaining<Program>();

// --- HTTP & docs ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();

var app = builder.Build();

// --- Middleware pipeline ---
app.UseSerilogRequestLogging();
app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();

// --- Endpoints ---
app.MapOrderEndpoints();
app.MapHealthEndpoints();

// --- Auto-migrate in dev/test ---
if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Testing"))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.Run();

// Expose Program to test project for WebApplicationFactory
public partial class Program;
