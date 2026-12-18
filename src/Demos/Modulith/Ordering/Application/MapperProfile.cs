namespace Adnc.Modulith.Ordering.Application;

internal class MapperProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Order, OrderDto>();
    }
}
