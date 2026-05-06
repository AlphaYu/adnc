namespace Adnc.Modulith.Customer.Application.Contracts.Interfaces;

public interface ICustomerAppService : ICustomerReadService, IAppService
{
    Task<ServiceResult<IdDto>> CreateAsync(CustomerCreationDto input);

    Task<ServiceResult<IdDto>> RechargeAsync(long id, CustomerRechargeDto input);
}
