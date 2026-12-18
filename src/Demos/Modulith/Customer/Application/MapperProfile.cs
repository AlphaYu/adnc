namespace Adnc.Modulith.Customer.Application;

internal class MapperProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Repository.Entities.Customer, CustomerDto>();
    }
}
