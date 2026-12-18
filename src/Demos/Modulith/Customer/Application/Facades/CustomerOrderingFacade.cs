namespace Adnc.Modulith.Customer.Application.Facades;

internal class CustomerOrderingFacade(IEfRepository<Repository.Entities.Customer> customerRepo) : ICustomerOrderingFacade
{
    public async Task<OrderingCustomerSnapshotDto?> GetOrderingCustomerSnapshotAsync(long customerId)
    {
        var customer = await customerRepo.FetchAsync(x => x.Id == customerId);
        if (customer is null)
        {
            return null;
        }

        return new OrderingCustomerSnapshotDto
        {
            Id = customer.Id,
            Balance = customer.Balance
        };
    }
}
