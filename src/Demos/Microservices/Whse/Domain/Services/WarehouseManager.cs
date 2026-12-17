using Adnc.Demo.Whse.Domain.Aggregates.WarehouseAggregate;
using Adnc.Demo.Whse.Domain.Repositories;

namespace Adnc.Demo.Whse.Domain.Services;

public class WarehouseManager(IWarehouseRepository warehouseRepo) : IDomainService
{
    /// <summary>
    /// Create a warehouse shelf
    /// </summary>
    /// <param name="id"></param>
    /// <param name="positionCode">Position code</param>
    /// <param name="positionDescription">Position description</param>
    /// <returns></returns>
    /// <exception cref="DomainRuleException"></exception>
    public async Task<Warehouse> CreateAsync(long id,string positionCode, string positionDescription)
    {
        var exists = await warehouseRepo.ExistsByPositionCodeAsync(positionCode);
        if (exists)
        {
            throw new DomainRuleException($"positionCode exists({positionCode})");
        }

        return new Warehouse(
            id
            , new WarehousePosition(positionCode, positionDescription)
        );
    }

    /// <summary>
    /// Assign the shelf to a product
    /// </summary>
    /// <param name="warehouse"></param>
    /// <param name="productId"></param>
    /// <returns></returns>
    public async Task AllocateShelfToProductAsync(Warehouse warehouse, long productId)
    {
        if (warehouse is null)
        {
            throw new DomainValidationException($"{nameof(warehouse)} cannot be null.");
        }

        var existWarehouse = await warehouseRepo.GetByProductIdAsync(productId);

        // A product can only be assigned to one shelf, but the assigned shelf can be changed.
        if (existWarehouse != null && existWarehouse.Id != warehouse.Id)
        {
            throw new DomainRuleException($"exist warehouse ({productId})");
        }

        warehouse.SetProductId(productId);
    }

    /// <summary>
    /// Reserve inventory
    /// </summary>
    /// <param name="orderId"></param>
    /// <param name="blockQtyProductsInfo"></param>
    /// <param name="warehouses"></param>
    /// <returns></returns>
    public (bool IsSuccess, string Remark) BlockQty(long orderId, Dictionary<long, int> blockQtyProductsInfo, List<Warehouse> warehouses)
    {
        var isSuccess = false;
        var remark = string.Empty;

        if (blockQtyProductsInfo is null || blockQtyProductsInfo.Count == 0)
        {
            throw new DomainValidationException($"{nameof(blockQtyProductsInfo)} cannot be null or empty.");
        }

        if (warehouses is null || warehouses.Count == 0)
        {
            throw new DomainValidationException($"{nameof(warehouses)} cannot be null or empty.");
        }

        if (orderId <= 0)
        {
            remark += $"{orderId} has an invalid order ID";
        }
        else if (blockQtyProductsInfo.Count == 0)
        {
            remark += "Product quantity is empty";
        }
        else if (warehouses.Count == 0)
        {
            remark += "Warehouse quantity is empty";
        }
        else if (warehouses.Count != blockQtyProductsInfo.Count)
        {
            remark += remark + "Product quantity does not match inventory quantity";
        }
        else
        {
            try
            {
                // Business logic exceptions need to be caught here.
                foreach (var productId in blockQtyProductsInfo.Keys)
                {
                    var needBlockQty = blockQtyProductsInfo[productId];
                    var warehouse = warehouses.First(x => x.ProductId == productId);
                    warehouse.BlockQty(needBlockQty);
                }
            }
            catch (Exception ex)
            {
                remark += ex.Message;
            }
        }

        // All inventory reservations succeeded.
        isSuccess = string.IsNullOrEmpty(remark);

        return (isSuccess, remark);
    }
}
