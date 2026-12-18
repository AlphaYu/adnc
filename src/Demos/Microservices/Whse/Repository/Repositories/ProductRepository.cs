using Adnc.Demo.Whse.Domain.Aggregates.ProductAggregate;
using Adnc.Demo.Whse.Domain.Repositories;
using Adnc.Infra.Repository;

namespace Adnc.Demo.Whse.Repository.Repositories;

public sealed class ProductRepository(IEfBasicRepository<Product> repository) : IProductRepository
{
    public Task<bool> ExistsBySkuAsync(string sku) => repository.AnyAsync(product => product.Sku == sku);

    public Task<bool> ExistsByNameAsync(string name) => repository.AnyAsync(product => product.Name == name);
}
