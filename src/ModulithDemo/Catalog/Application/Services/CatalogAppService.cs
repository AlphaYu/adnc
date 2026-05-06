namespace Adnc.Modulith.Catalog.Application.Services;

public class CatalogAppService(IEfRepository<Product> productRepo) : AbstractAppService, ICatalogAppService, ICatalogReadService
{
    public async Task<ServiceResult<IdDto>> CreateAsync(ProductCreationDto input)
    {
        var product = new Product
        {
            Id = IdGenerater.GetNextId(),
            Name = input.Name,
            Price = input.Price,
            Stock = input.Stock
        };

        await productRepo.InsertAsync(product);

        return new IdDto(product.Id);
    }

    public async Task<ProductDto?> GetAsync(long id)
    {
        var product = await productRepo.FetchAsync(x => x.Id == id);
        return product is null ? null : Mapper.Map<ProductDto>(product);
    }
}
