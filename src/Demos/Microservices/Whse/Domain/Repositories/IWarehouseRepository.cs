using Adnc.Demo.Whse.Domain.Aggregates.WarehouseAggregate;

namespace Adnc.Demo.Whse.Domain.Repositories;

public interface IWarehouseRepository
{
    Task<bool> ExistsByPositionCodeAsync(string positionCode);

    Task<Warehouse?> GetByProductIdAsync(long productId);
}
