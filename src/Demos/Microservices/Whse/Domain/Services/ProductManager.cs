using Adnc.Demo.Whse.Domain.Aggregates;
using Adnc.Demo.Whse.Domain.Aggregates.ProductAggregate;
using Adnc.Demo.Whse.Domain.Repositories;

namespace Adnc.Demo.Whse.Domain.Services;

public class ProductManager(IProductRepository productRepo) : IDomainService
{
    /// <summary>
    /// Create a product
    /// </summary>
    ///  <param name="id"></param>
    /// <param name="sku"></param>
    /// <param name="price"></param>
    /// <param name="name"></param>
    /// <param name="unit"></param>
    /// <param name="describe"></param>
    /// <returns></returns>
    public virtual async Task<Product> CreateAsync(long id,string sku, decimal price, string name, string unit, string describe = "")
    {
        var exists = await productRepo.ExistsBySkuAsync(sku);
        if (exists)
        {
            throw new DomainRuleException($"sku exists({sku})");
        }

        exists = await productRepo.ExistsByNameAsync(name);
        if (exists)
        {
            throw new DomainRuleException($"name exists{name}");
        }

        return new Product(
                            id
                            , sku
                            , price
                            , name
                            , unit
                            , describe
                            );
    }

    /// <summary>
    /// Change the SKU
    /// </summary>
    /// <param name="product"></param>
    /// <param name="newSku"></param>
    /// <returns></returns>
    public virtual async Task ChangeSkuAsync(Product product, string newSku)
    {
        if (product is null)
        {
            throw new DomainValidationException($"{nameof(product)} cannot be null.");
        }

        if (string.Equals(product.Sku, newSku, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var exists = await productRepo.ExistsBySkuAsync(newSku);
        if (exists)
        {
            throw new DomainRuleException($"sku exists({newSku})");
        }

        product.SetSku(newSku);
    }

    /// <summary>
    /// Change the product name
    /// </summary>
    /// <param name="product"></param>
    /// <param name="newName"></param>
    /// <returns></returns>
    public virtual async Task ChangeNameAsync(Product product, string newName)
    {
        if (product is null)
        {
            throw new DomainValidationException($"{nameof(product)} cannot be null.");
        }

        if (string.Equals(product.Name, newName, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var exists = await productRepo.ExistsByNameAsync(newName);
        if (exists)
        {
            throw new DomainRuleException($"name exists{newName}");
        }

        product.SetName(newName);
    }

    /// <summary>
    /// Put a product on sale
    /// </summary>
    /// <param name="product"></param>
    /// <param name="reason"></param>
    /// <returns></returns>
    public virtual void PutOnSale(Product product, string reason)
    {
        if (product is null)
        {
            throw new DomainValidationException($"{nameof(product)} cannot be null.");
        }

        product.SetStatus(new ProductStatus(ProductStatusCodes.SaleOn, reason));
    }
}
