namespace Adnc.Modulith.Customer.Application.Validators;

public class CustomerCreationDtoValidator : AbstractValidator<CustomerCreationDto>
{
    public CustomerCreationDtoValidator()
    {
        RuleFor(x => x.Account).NotEmpty().MaximumLength(Repository.Entities.Customer.Account_MaxLength);
        RuleFor(x => x.Nickname).NotEmpty().MaximumLength(Repository.Entities.Customer.Nickname_MaxLength);
    }
}

public class CustomerRechargeDtoValidator : AbstractValidator<CustomerRechargeDto>
{
    public CustomerRechargeDtoValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}
