namespace Adnc.Modulith.Ordering.Application;

public class MapperProfile : Profile
{
    public MapperProfile()
    {
        CreateMap<Order, OrderDto>();
    }
}
