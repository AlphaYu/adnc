namespace Adnc.Modulith.Catalog.Application.Contracts.Interfaces;

public interface ICatalogReadService : IAppReadService
{
    Task<ProductDto?> GetAsync(long id);
}
