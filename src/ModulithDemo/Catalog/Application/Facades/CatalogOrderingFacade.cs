namespace Adnc.Modulith.Catalog.Application.Facades;

internal class CatalogOrderingFacade(IEfRepository<Product> productRepo) : ICatalogOrderingFacade
{
    public async Task<OrderingProductSnapshotDto?> GetOrderingProductSnapshotAsync(long productId)
    {
        var product = await productRepo.FetchAsync(x => x.Id == productId);
        if (product is null)
        {
            return null;
        }

        return new OrderingProductSnapshotDto
        {
            Id = product.Id,
            UnitPrice = product.Price
        };
    }
}
