using Adnc.Shared.Application.Contracts.Attributes;

namespace Adnc.Modulith.Customer.Application.Contracts.Interfaces;

public interface ICustomerAppService : IAppService
{
    [OperateLog(LogName = "Create customer")]
    Task<ServiceResult<IdDto>> CreateAsync(CustomerCreationDto input);

    [OperateLog(LogName = "Get customer")]
    Task<CustomerDto?> GetAsync(long id);

    [OperateLog(LogName = "Recharge customer")]
    Task<ServiceResult<IdDto>> RechargeAsync(long id, CustomerRechargeDto input);
}
