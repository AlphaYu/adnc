namespace Adnc.Modulith.Catalog.Application;

public class MapperProfile : Profile
{
    public MapperProfile()
    {
        CreateMap<Product, ProductDto>();
    }
}
