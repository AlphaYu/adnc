using Adnc.Demo.Cust.Api.Application.Contracts.Dtos.Customer;
using Mapster;

namespace Adnc.Demo.Cust.Api.Application;

public class CustProfile : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<CustomerCreationDto, Customer>();
        config.NewConfig<Customer, CustomerDto>();
        config.NewConfig<TransactionLog, TransactionLogDto>();
    }
}
