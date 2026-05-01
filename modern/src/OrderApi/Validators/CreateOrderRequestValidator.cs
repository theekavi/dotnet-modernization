using FluentValidation;
using OrderApi.Models;

namespace OrderApi.Validators;

public sealed class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    public CreateOrderRequestValidator()
    {
        RuleFor(r => r.CustomerEmail)
            .NotEmpty().WithMessage("Customer email is required")
            .EmailAddress().WithMessage("Customer email must be a valid email")
            .MaximumLength(255);

        RuleFor(r => r.Items)
            .NotEmpty().WithMessage("Order must contain at least one item");

        RuleForEach(r => r.Items).SetValidator(new OrderItemRequestValidator());
    }
}

public sealed class OrderItemRequestValidator : AbstractValidator<OrderItemRequest>
{
    public OrderItemRequestValidator()
    {
        RuleFor(i => i.Sku).NotEmpty().MaximumLength(64);
        RuleFor(i => i.Quantity).GreaterThan(0).LessThanOrEqualTo(10_000);
        RuleFor(i => i.UnitPrice).GreaterThanOrEqualTo(0).PrecisionScale(12, 2, false);
    }
}
