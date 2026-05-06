namespace Adnc.Modulith.Customer.Application.Contracts.Interfaces;

public interface ICustomerReadService : IAppReadService
{
    Task<CustomerDto?> GetAsync(long id);
}
