namespace Adnc.Modulith.Catalog.Application.Contracts.Interfaces;

public interface ICatalogAppService : IAppService
{
    Task<ServiceResult<IdDto>> CreateAsync(ProductCreationDto input);

    Task<ProductDto?> GetAsync(long id);
}
