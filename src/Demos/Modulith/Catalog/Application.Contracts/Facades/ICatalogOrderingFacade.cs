namespace Adnc.Modulith.Catalog.Application.Contracts.Facades;

public interface ICatalogOrderingFacade : IAppFacade
{
    Task<OrderingProductSnapshotDto?> GetOrderingProductSnapshotAsync(long productId);
}
