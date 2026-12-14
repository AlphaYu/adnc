using Adnc.Shared.Application.Contracts.Attributes;

namespace Adnc.Modulith.Ordering.Application.Contracts.Interfaces;

public interface IOrderingAppService : IAppService
{
    [OperateLog(LogName = "Create order")]
    [UnitOfWork(Distributed = true)]
    Task<ServiceResult<IdDto>> CreateAsync(OrderCreationDto input);

    [OperateLog(LogName = "Order details")]
    Task<OrderDto?> GetAsync(long id);
}
