using Adnc.Shared.Application.Contracts.Attributes;

namespace Adnc.Modulith.Catalog.Application.Contracts.Interfaces;

public interface ICatalogAppService : IAppService
{
    [OperateLog(LogName = "Create product")]
    Task<ServiceResult<IdDto>> CreateAsync(ProductCreationDto input);

    [OperateLog(LogName = "Get product")]
    Task<ProductDto?> GetAsync(long id);
}
