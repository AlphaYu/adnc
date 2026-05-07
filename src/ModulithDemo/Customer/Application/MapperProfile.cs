namespace Adnc.Modulith.Customer.Application;

internal class MapperProfile : Profile
{
    public MapperProfile()
    {
        CreateMap<Repository.Entities.Customer, CustomerDto>();
    }
}
