namespace Adnc.Modulith.Customer.Application.Validators;

internal class CustomerCreationDtoValidator : AbstractValidator<CustomerCreationDto>
{
    public CustomerCreationDtoValidator()
    {
        RuleFor(x => x.Account).NotEmpty().MaximumLength(Repository.Entities.Customer.Account_MaxLength);
        RuleFor(x => x.Nickname).NotEmpty().MaximumLength(Repository.Entities.Customer.Nickname_MaxLength);
    }
}

internal class CustomerRechargeDtoValidator : AbstractValidator<CustomerRechargeDto>
{
    public CustomerRechargeDtoValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}
