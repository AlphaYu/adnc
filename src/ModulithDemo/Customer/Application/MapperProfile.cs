namespace Adnc.Modulith.Customer.Application;

public class MapperProfile : Profile
{
    public MapperProfile()
    {
        CreateMap<Repository.Entities.Customer, CustomerDto>();
    }
}
