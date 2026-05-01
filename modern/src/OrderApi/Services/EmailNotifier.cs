using OrderApi.Models;

namespace OrderApi.Services;

public interface IEmailNotifier
{
    Task SendOrderConfirmationAsync(Order order, CancellationToken ct);
}

/// <summary>
/// Dev/test implementation. Replace with SendGrid/Mailgun/SES in production.
/// </summary>
public sealed class ConsoleEmailNotifier(ILogger<ConsoleEmailNotifier> log) : IEmailNotifier
{
    public Task SendOrderConfirmationAsync(Order order, CancellationToken ct)
    {
        log.LogInformation("[email] confirmation → {Email} for order {OrderId} ({Total:C})",
            order.CustomerEmail, order.Id, order.TotalAmount);
        return Task.CompletedTask;
    }
}
