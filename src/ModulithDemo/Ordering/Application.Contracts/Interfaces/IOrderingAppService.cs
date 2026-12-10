namespace Adnc.Modulith.Ordering.Application.Contracts.Interfaces;

public interface IOrderingAppService : IAppService
{
    Task<ServiceResult<IdDto>> CreateAsync(OrderCreationDto input);

    Task<OrderDto?> GetAsync(long id);

    Task<ServiceResult<IdDto>> RetryCompensationsAsync(long id);
}
