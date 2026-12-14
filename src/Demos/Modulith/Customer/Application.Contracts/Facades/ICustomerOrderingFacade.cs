namespace Adnc.Modulith.Customer.Application.Contracts.Facades;

public interface ICustomerOrderingFacade : IAppFacade
{
    Task<OrderingCustomerSnapshotDto?> GetOrderingCustomerSnapshotAsync(long customerId);
}
