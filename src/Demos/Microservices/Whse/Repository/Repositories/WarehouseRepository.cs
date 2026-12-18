using Adnc.Demo.Whse.Domain.Aggregates.WarehouseAggregate;
using Adnc.Demo.Whse.Domain.Repositories;
using Adnc.Infra.Repository;
using Microsoft.EntityFrameworkCore;

namespace Adnc.Demo.Whse.Repository.Repositories;

public sealed class WarehouseRepository(IEfBasicRepository<Warehouse> repository) : IWarehouseRepository
{
    public Task<bool> ExistsByPositionCodeAsync(string positionCode)
        => repository.AnyAsync(warehouse => warehouse.Position.Code == positionCode);

    public Task<Warehouse?> GetByProductIdAsync(long productId)
        => repository.GetQueryable().SingleOrDefaultAsync(warehouse => warehouse.ProductId == productId);
}
