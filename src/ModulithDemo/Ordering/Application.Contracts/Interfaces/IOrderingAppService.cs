namespace Adnc.Modulith.Ordering.Application.Contracts.Interfaces;

public interface IOrderingAppService : IAppService
{
    [UnitOfWork(Distributed = true)]
    Task<ServiceResult<IdDto>> CreateAsync(OrderCreationDto input);

    Task<OrderDto?> GetAsync(long id);

    [UnitOfWork(Distributed = true)]
    Task<ServiceResult<IdDto>> RetryCompensationsAsync(long id);
}
