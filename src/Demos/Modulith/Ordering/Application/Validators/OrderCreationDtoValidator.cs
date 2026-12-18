namespace Adnc.Modulith.Ordering.Application.Validators;

internal class OrderCreationDtoValidator : AbstractValidator<OrderCreationDto>
{
    public OrderCreationDtoValidator()
    {
        RuleFor(x => x.CustomerId).GreaterThan(0);
        RuleFor(x => x.ProductId).GreaterThan(0);
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}
