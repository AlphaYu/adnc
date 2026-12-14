namespace Adnc.Modulith.Customer.Application.Contracts.Dtos;

public class CustomerCreationDto
{
    public string Account { get; set; } = string.Empty;

    public string Nickname { get; set; } = string.Empty;
}

public class CustomerRechargeDto
{
    public decimal Amount { get; set; }
}

public class CustomerDto
{
    public long Id { get; set; }

    public string Account { get; set; } = string.Empty;

    public string Nickname { get; set; } = string.Empty;

    public decimal Balance { get; set; }
}
