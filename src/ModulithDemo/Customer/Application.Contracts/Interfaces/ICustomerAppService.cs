namespace Adnc.Modulith.Customer.Application.Contracts.Interfaces;

public interface ICustomerAppService : IAppService
{
    Task<ServiceResult<IdDto>> CreateAsync(CustomerCreationDto input);

    Task<CustomerDto?> GetAsync(long id);

    Task<ServiceResult<IdDto>> RechargeAsync(long id, CustomerRechargeDto input);
}
