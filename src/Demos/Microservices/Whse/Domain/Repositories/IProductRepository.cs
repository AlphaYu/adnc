namespace Adnc.Demo.Whse.Domain.Repositories;

public interface IProductRepository
{
    Task<bool> ExistsBySkuAsync(string sku);

    Task<bool> ExistsByNameAsync(string name);
}
