using Adnc.Demo.Whse.Application.Contracts.Dtos.Product;
using Adnc.Demo.Whse.Application.Contracts.Dtos.Warehouse;
using Mapster;

namespace Adnc.Demo.Whse.Application;

public class WhseProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Product, ProductDto>();
        config.NewConfig<Warehouse, WarehouseDto>();
    }
}
