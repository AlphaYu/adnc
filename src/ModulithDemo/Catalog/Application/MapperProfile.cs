namespace Adnc.Modulith.Catalog.Application;

internal class MapperProfile : Profile
{
    public MapperProfile()
    {
        CreateMap<Product, ProductDto>();
    }
}
