namespace Adnc.Modulith.Catalog.Application.Contracts.Interfaces;

public interface ICatalogAppService : ICatalogReadService, IAppService
{
    Task<ServiceResult<IdDto>> CreateAsync(ProductCreationDto input);
}
