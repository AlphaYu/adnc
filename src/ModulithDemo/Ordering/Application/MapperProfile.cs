namespace Adnc.Modulith.Ordering.Application;

internal class MapperProfile : Profile
{
    public MapperProfile()
    {
        CreateMap<Order, OrderDto>();
    }
}
