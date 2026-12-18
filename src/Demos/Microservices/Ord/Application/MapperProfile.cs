using Adnc.Demo.Ord.Application.Contracts.Dtos.Order;
using Mapster;

namespace Adnc.Demo.Ord.Application;

public class OrdProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Order, OrderDto>();
        config.NewConfig<OrderItem, OrderDto.OrderItemDto>();
    }
}
